using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace PrimaryUserWeb.Models
{
    public class DataSourceStat
    {
        public string Name { get; set; }
        public int Count { get; set; }
        public bool IsActive { get; set; }
    }
}