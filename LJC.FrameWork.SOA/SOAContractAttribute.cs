using System;

namespace LJC.FrameWork.SOA
{
    /// <summary>
    /// 标记总线契约接口。契约只允许其定义者服务（OwnerServiceNo）调用。
    /// </summary>
    [AttributeUsage(AttributeTargets.Interface, AllowMultiple = false, Inherited = false)]
    public class SOAContractAttribute : Attribute
    {
        public SOAContractAttribute(int ownerServiceNo)
        {
            OwnerServiceNo = ownerServiceNo;
        }

        /// <summary>
        /// 契约定义者服务号，同时也是唯一允许的调用者服务号
        /// </summary>
        public int OwnerServiceNo
        {
            get;
            private set;
        }

        /// <summary>
        /// 契约名称，不填则使用接口全名
        /// </summary>
        public string Name
        {
            get;
            set;
        }

        /// <summary>
        /// 契约版本，默认1
        /// </summary>
        public int Version
        {
            get;
            set;
        } = 1;

        /// <summary>
        /// 是否允许任意服务调用该契约。默认false，仅允许 OwnerServiceNo 调用
        /// </summary>
        public bool AllowAnyCaller
        {
            get;
            set;
        }
    }

    /// <summary>
    /// 标记契约方法对应的总线命令名，不标记则使用方法名
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public class SOACommandAttribute : Attribute
    {
        public SOACommandAttribute()
        {
        }

        public SOACommandAttribute(string name)
        {
            Name = name;
        }

        public string Name
        {
            get;
            set;
        }
    }
}
