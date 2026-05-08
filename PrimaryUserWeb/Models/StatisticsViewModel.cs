namespace PrimaryUserWeb.Models
{
    public class StatisticsViewModel
    {
        public int TotalComputers { get; set; }
        public int UniqueUsers { get; set; }
        public int InactiveUsers { get; set; }
        public double AverageLoginCount15Days { get; set; }
        public double AverageConfidenceScore { get; set; }
        public ChartViewModel CountryChartData { get; set; }
        public ChartViewModel TopUsersChartData { get; set; }

        public StatisticsViewModel()
        {
            CountryChartData = new ChartViewModel();
            TopUsersChartData = new ChartViewModel();
        }
    }
}