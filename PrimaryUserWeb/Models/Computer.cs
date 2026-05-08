using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace PrimaryUserWeb.Models
{
    [Table("LookUp")]
    public class Computer
    {
        public string Name { get; set; }
        public string User { get; set; }
        public string Score { get; set; }
        public string Classement { get; set; }
        public List<string> DataSources { get; set; }

        public Computer()
        {
            DataSources = new List<string>();
        }
    }
}