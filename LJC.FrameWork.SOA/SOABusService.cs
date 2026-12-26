using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using LJC.FrameWork.EntityBuf;
using LJC.FrameWork.SocketApplication;

namespace LJC.FrameWork.SOA
{
    /// <summary>
    /// 总线服务基类。继承本类即支持总线契约：
    /// 1. 自动扫描实现的 [SOAContract] 接口并注册契约方法；
    /// 2. 处理 ESB Server 转发的 DoSOABusTransferRequest；
    /// 3. 提供 BusCall 调用其他服务的总线契约（仅允许契约定义者调用）。
    /// </summary>
    public abstract class SOABusService : ESBService, ISOABusService
    {
        protected SOABusService(string serverIP, int serverPort, int sNo, bool supportTcpServiceRedirect = false, bool supportUdpServiceRedirect = false,
            string serviceName = null, string endPointName = null)
            : base(serverIP, serverPort, sNo, supportTcpServiceRedirect, supportUdpServiceRedirect, serviceName, endPointName)
        {
        }

        protected SOABusService(int sNo, bool supportTcpServiceRidrect = false, bool supportUdpServiceRedirect = false,
            string serviceName = null, string endPointName = null)
            : base(sNo, supportTcpServiceRidrect, supportUdpServiceRedirect, serviceName, endPointName)
        {
        }

        private sealed class BusHandlerEntry
        {
            public SOAContractAttribute Contract { get; set; }
            public Type ContractType { get; set; }
            public MethodInfo Method { get; set; }
            public string CommandName { get; set; }
            public object Target { get; set; }
        }

        private readonly object _busHandlerLock = new object();
        private Dictionary<string, BusHandlerEntry> _busHandlers;

        private Dictionary<string, BusHandlerEntry> GetBusHandlers()
        {
            if (_busHandlers != null)
            {
                return _busHandlers;
            }

            lock (_busHandlerLock)
            {
                if (_busHandlers == null)
                {
                    var map = new Dictionary<string, BusHandlerEntry>(StringComparer.Ordinal);
                    foreach (var contractType in this.GetType().GetInterfaces())
                    {
                        RegisterBusContract(this, contractType, map);
                    }
                    _busHandlers = map;
                }

                return _busHandlers;
            }
        }

        private static void RegisterBusContract(object target, Type contractType, Dictionary<string, BusHandlerEntry> map)
        {
            var contractAttr = SOABusHelper.GetContractAttribute(contractType);
            if (contractAttr == null)
            {
                return;
            }

            var contractName = SOABusHelper.GetContractName(contractAttr, contractType);
            foreach (var method in contractType.GetMethods())
            {
                var commandName = SOABusHelper.GetCommandName(method);
                var key = SOABusHelper.BuildKey(contractName, contractAttr.Version, commandName);
                map[key] = new BusHandlerEntry
                {
                    Contract = contractAttr,
                    ContractType = contractType,
                    Method = method,
                    CommandName = commandName,
                    Target = target
                };
            }
        }

        /// <summary>
        /// 显式注册契约处理器（handler 需实现标记了 SOAContractAttribute 的契约接口）
        /// </summary>
        protected void RegisterBusHandler<TContract>(object handler)
        {
            if (handler == null)
            {
                throw new ArgumentNullException("handler");
            }

            var contractType = typeof(TContract);
            var contractAttr = SOABusHelper.GetContractAttribute(contractType);
            if (contractAttr == null || !contractType.IsInterface)
            {
                throw new ArgumentException("契约必须是标记了SOAContractAttribute的接口:" + contractType.FullName);
            }

            if (!contractType.IsAssignableFrom(handler.GetType()))
            {
                throw new ArgumentException("handler未实现契约:" + contractType.FullName);
            }

            var map = GetBusHandlers();
            lock (_busHandlerLock)
            {
                RegisterBusContract(handler, contractType, map);
            }
        }

        /// <summary>
        /// 调用总线契约。仅允许契约定义者服务调用自己的契约
        /// </summary>
        protected TResponse BusCall<TContract, TResponse>(int targetServiceNo, string command, object request = null, int timeOut = 30000)
        {
            var contractType = typeof(TContract);
            var contractAttr = SOABusHelper.GetContractAttribute(contractType);
            if (contractAttr == null)
            {
                throw new InvalidOperationException("类型不是总线契约，未标记SOAContractAttribute:" + contractType.FullName);
            }

            if (!SOABusHelper.IsCallerAllowed(contractAttr, this.ServiceNo))
            {
                throw new InvalidOperationException(string.Format("当前服务号:{0}不允许调用契约{1}(定义者服务号:{2})",
                    this.ServiceNo, SOABusHelper.GetContractName(contractAttr, contractType), contractAttr.OwnerServiceNo));
            }

            var resolvedCommand = SOABusHelper.ResolveCallCommandName(contractType, command);
            if (resolvedCommand == null)
            {
                throw new InvalidOperationException(string.Format("契约{0}中不存在命令:{1}", contractType.FullName, command));
            }

            var busRequest = new SOABusRequest
            {
                ServiceNo = targetServiceNo,
                CallerServiceNo = this.ServiceNo,
                CallerServiceName = this.ServiceName ?? string.Empty,
                Contract = SOABusHelper.GetContractName(contractAttr, contractType),
                ContractVersion = contractAttr.Version,
                Command = resolvedCommand,
                Payload = request == null ? null : EntityBufCore.Serialize(request),
                RequestTime = DateTime.Now
            };

            var msg = new Message((int)SOAMessageType.DoSOABusRequest);
            msg.MessageHeader.TransactionID = SocketApplicationComm.GetSeqNum();
            msg.SetMessageBody(busRequest);

            return SendMessageAnsy<TResponse>(msg, timeOut);
        }

        public object ExecuteBusRequest(SOABusRequest busRequest, Dictionary<string, string> header)
        {
            if (busRequest == null)
            {
                throw new SOAException("总线请求为空");
            }

            var contractName = busRequest.Contract ?? string.Empty;
            var commandName = busRequest.Command ?? string.Empty;
            var key = SOABusHelper.BuildKey(contractName, busRequest.ContractVersion, commandName);
            BusHandlerEntry entry = null;
            if (!GetBusHandlers().TryGetValue(key, out entry))
            {
                throw new SOAException(string.Format("服务{0}未实现契约命令:{1}.{2}(v{3})",
                    ServiceNo, contractName, commandName, busRequest.ContractVersion));
            }

            if (!SOABusHelper.IsCallerAllowed(entry.Contract, busRequest.CallerServiceNo))
            {
                throw new SOAException(string.Format("未授权调用:契约{0}不允许调用者服务号:{1}调用",
                    contractName, busRequest.CallerServiceNo));
            }

            var parameters = entry.Method.GetParameters();
            object[] args;
            if (parameters.Length == 0)
            {
                args = new object[0];
            }
            else if (parameters.Length == 1)
            {
                args = new object[] { busRequest.Payload == null ? null : EntityBufCore.DeSerialize(parameters[0].ParameterType, busRequest.Payload) };
            }
            else
            {
                throw new SOAException("总线契约方法只支持0个或1个参数:" + entry.Method.Name);
            }

            var previous = SOABusContext.Current;
            SOABusContext.Current = new SOABusContext
            {
                CallerServiceNo = busRequest.CallerServiceNo,
                CallerServiceName = busRequest.CallerServiceName ?? string.Empty,
                TargetServiceNo = ServiceNo,
                Contract = contractName,
                ContractVersion = busRequest.ContractVersion,
                Command = commandName,
                ClientId = busRequest.ClientId,
                Header = header
            };

            try
            {
                try
                {
                    return entry.Method.Invoke(entry.Target, args);
                }
                catch (TargetInvocationException ex)
                {
                    if (ex.InnerException != null)
                    {
                        throw ex.InnerException;
                    }
                    throw;
                }
            }
            finally
            {
                SOABusContext.Current = previous;
            }
        }

        public string[] GetBusCommands()
        {
            return GetBusHandlers().Keys.ToArray();
        }

        protected override byte[] DoMessage(Message message)
        {
            if (message.IsMessage((int)SOAMessageType.DoSOABusResponse))
            {
                var resp = message.GetMessageBody<SOABusResponse>();
                if (resp != null && !resp.IsSuccess)
                {
                    throw new Exception(resp.ErrMsg);
                }
                return resp?.Result;
            }

            return base.DoMessage(message);
        }
    }
}
