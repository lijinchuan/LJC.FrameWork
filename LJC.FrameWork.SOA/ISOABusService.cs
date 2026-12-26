using System.Collections.Generic;

namespace LJC.FrameWork.SOA
{
    /// <summary>
    /// 支持总线契约的服务接口。
    /// 需要响应总线契约的服务应实现该接口（通常通过继承 SOABusService）。
    /// </summary>
    public interface ISOABusService
    {
        /// <summary>
        /// 执行总线契约命令
        /// </summary>
        object ExecuteBusRequest(SOABusRequest request, Dictionary<string, string> header);

        /// <summary>
        /// 当前服务支持的总线命令列表
        /// </summary>
        string[] GetBusCommands();
    }
}
