using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BVD.RevitSecurity.Core.Models
{
    public class SecurityData
    {
        public bool IsLocked { get; set; }

        public string PasswordHash { get; set; }

        public string Salt { get; set; }
    }
}
