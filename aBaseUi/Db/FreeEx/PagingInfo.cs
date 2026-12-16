using FreeSql.Internal.CommonProvider;
using FreeSql.Internal.Model;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Drawing.Printing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BaseUi
{
    public class PagingInfo : BasePagingInfo
    {
        public PagingInfo(int pageNumber, int pageSize = 20) : base()
        {
            base.PageNumber = pageNumber;
            base.PageSize = pageSize;
        }

        /// <summary>
        /// 页大小
        /// </summary>
        public int PageCount { get => Math.Max(1, (int)Math.Ceiling(Count / (double)PageSize)); }
    }
}
