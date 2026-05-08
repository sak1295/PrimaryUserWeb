using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace PrimaryUserWeb.Models
{
    public class SearchResultViewModel
    {
        public string PcName { get; set; }
        public string UserName { get; set; }
        public List<ComputerInfo> Users { get; set; } = new List<ComputerInfo>(); 
    }



    public class ComputerInfo
    {
        public string Name { get; set; }
        public string User { get; set; }
        public string DisplayName { get; set; }
        public string Score { get; set; }
        public string Classement { get; set; }
        public List<string> DataSources { get; set; } = new List<string>();
    }

}
