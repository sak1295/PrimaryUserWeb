using System.Collections.Generic;

namespace PrimaryUserWeb.Models
{
    public class ChartViewModel
    {
        public List<string> Labels { get; set; }
        public List<int> Data { get; set; }
        public List<string> BackgroundColors { get; set; }

        public ChartViewModel()
        {
            Labels = new List<string>();
            Data = new List<int>();
            BackgroundColors = new List<string>();
        }
    }
}