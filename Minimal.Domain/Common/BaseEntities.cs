using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Minimal.Domain.Common
{
    public class BaseEntities
    {
        public int CreatedBy { get; set; }
        public bool IsDeleted { get; set; }
    }
}
