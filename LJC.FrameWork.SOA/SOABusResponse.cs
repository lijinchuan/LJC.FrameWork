using System;

namespace LJC.FrameWork.SOA
{
    /// <summary>
    /// 总线调用响应
    /// </summary>
    public class SOABusResponse
    {
        public string ClientId
        {
            get;
            set;
        }

        public string ClientTransactionID
        {
            get;
            set;
        }

        public bool IsSuccess
        {
            get;
            set;
        }

        public string ErrMsg
        {
            get;
            set;
        }

        public byte[] Result
        {
            get;
            set;
        }

        public DateTime ResponseTime
        {
            get;
            set;
        }
    }
}
