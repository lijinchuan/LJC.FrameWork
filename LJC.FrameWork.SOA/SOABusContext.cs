using System;
using System.Collections.Generic;
using System.Threading;

namespace LJC.FrameWork.SOA
{
    /// <summary>
    /// 当前总线调用的上下文，契约实现方法中通过 SOABusContext.Current 获取调用者信息
    /// </summary>
    public class SOABusContext
    {
        private static readonly AsyncLocal<SOABusContext> _current = new AsyncLocal<SOABusContext>();

        public static SOABusContext Current
        {
            get
            {
                return _current.Value;
            }
            internal set
            {
                _current.Value = value;
            }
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

        public int TargetServiceNo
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

        public string ClientId
        {
            get;
            set;
        }

        public Dictionary<string, string> Header
        {
            get;
            set;
        }
    }
}
