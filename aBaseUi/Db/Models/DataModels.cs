using FreeSql.DataAnnotations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Ping9719.IoT.Demo
{
    [Table(Name = "test_table")]
    public class MyTestTable
    {
        [Column(IsIdentity = true, IsPrimary = true)]
        public long Id { get; set; }
        public string Info1 { get; set; }
        public string Info2 { get; set; }
        public string Status { get; set; }
        public DateTime Time { get; set; }
    }
}
