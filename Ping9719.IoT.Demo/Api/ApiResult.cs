using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo.Api
{
    public class ApiResult
    {
        public int Code { get; set; }
        public string Message { get; set; }

        public bool IsOk => Code == 200;
    }

    public class ApiResult<T> : ApiResult
    {
        public T Data { get; set; }
    }
}
