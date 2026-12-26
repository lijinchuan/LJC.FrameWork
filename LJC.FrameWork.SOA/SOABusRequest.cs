using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace LJC.FrameWork.SOA
{
    /// <summary>
    /// 总线调用请求。调用者信息在 ESB Server 转发时由服务端按会话写入，覆盖请求中的值。
    /// </summary>
    public class SOABusRequest
    {
        /// <summary>
        /// 目标服务号
        /// </summary>
        public int ServiceNo
        {
            get;
            set;
        }

        public int CallerServiceNo
        {
            get;
            set;
        }

        public string CallerServiceName
        {
            get;
            set;
        }

        public string Contract
        {
            get;
            set;
        }

        public int ContractVersion
        {
            get;
            set;
        }

        public string Command
        {
            get;
            set;
        }

        public byte[] Payload
        {
            get;
            set;
        }

        /// <summary>
        /// 请求来源会话（ESB Server 转发时填写）
        /// </summary>
        public string ClientId
        {
            get;
            set;
        }

        /// <summary>
        /// 请求事务号（ESB Server 转发时填写）
        /// </summary>
        public string ClientTransactionID
        {
            get;
            set;
        }

        public DateTime RequestTime
        {
            get;
            set;
        }
    }
}
