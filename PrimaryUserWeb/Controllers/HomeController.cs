using System;
using System.Web.Mvc;
using System.Data;
using System.Data.SqlClient;
using System.Configuration;
using System.IO;
using PrimaryUserWeb.Models;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Linq;
using Newtonsoft.Json;
using System.Security.Claims;

[Authorize]
public class HomeController : Controller
{
    private readonly string _connectionString;
    private bool _isConnected;

    public HomeController()
    {
        _connectionString = ConfigurationManager.ConnectionStrings["DefaultConnection"].ConnectionString;
    }

    public ActionResult Index()
    {
        try
        {
            var groupIds = new List<string>();
            var userGroups = new List<string>();

            if (ClaimsPrincipal.Current?.Claims != null)
            {
                groupIds = ClaimsPrincipal.Current.Claims
                    .Where(c => c.Type == "groups")
                    .Select(c => c.Value)
                    .ToList();

                userGroups = ClaimsPrincipal.Current.Claims
                    .Where(c => c.Type == "userGroup")
                    .Select(c => c.Value)
                    .ToList();
            }

            ViewBag.Groups = groupIds;
            ViewBag.UserGroups = userGroups;

            return View();
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"Erreur: {ex.Message}";
            return View();
        }
    }


    private string StandardizePCName(string pcName)
    {
        if (string.IsNullOrWhiteSpace(pcName))
            return string.Empty;
        return pcName.Trim().ToUpperInvariant();
    }

    private string ExtractSixDigits(string pcName)
    {
        var match = System.Text.RegularExpressions.Regex.Match(pcName, @"\d{6}");
        return match.Success ? match.Value : pcName;
    }

    [Authorize]
    public ActionResult Statistics()
    {
        var model = new StatisticsViewModel();

        try
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();

                using (var command = new SqlCommand(@"
    SELECT 
        COUNT(*) as TotalPCs,
        COUNT(DISTINCT [user]) as UniqueUsers,
        COUNT(CASE WHEN isActiveUser = 0 OR isActiveUser IS NULL THEN 1 END) as InactiveUsers,
        AVG(CAST(loginCount15Days AS FLOAT)) as AvgLogins15Days,
        AVG(CAST(confidenceScore AS FLOAT)) as AvgConfidenceScore
    FROM dbo.LookUp", connection))
                {
                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            model.TotalComputers = reader.GetInt32(0);
                            model.UniqueUsers = reader.GetInt32(1);
                            model.InactiveUsers = reader.GetInt32(2);
                            model.AverageLoginCount15Days = reader.IsDBNull(3) ? 0 : reader.GetDouble(3);
                            model.AverageConfidenceScore = reader.IsDBNull(4) ? 0 : reader.GetDouble(4);
                        }
                    }
                }

                using (var command = new SqlCommand(@"
                    SELECT LEFT([name], 2) as CountryCode,
                           COUNT(*) as PCCount
                    FROM dbo.LookUp
                    WHERE LEN([name]) >= 2
                    GROUP BY LEFT([name], 2)
                    ORDER BY PCCount DESC", connection))
                {
                    var labels = new List<string>();
                    var data = new List<int>();
                    var countryNames = new Dictionary<string, string>
                    {
                        {"FR", "France"}, {"US", "United States"}, {"UK", "United Kingdom"},
                        {"DE", "Germany"}, {"IT", "Italy"}, {"ES", "Spain"},
                        {"BE", "Belgium"}, {"NL", "Netherlands"}, {"CH", "Switzerland"},
                        {"PL", "Poland"}, {"SE", "Suede"}, {"SK", "Slovakia"},
                        {"AT", "Austria"}, {"CZ", "Czech"}, {"LU", "Luxembourg"}
                    };

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var countryCode = reader.GetString(0);
                            var pcCount = reader.GetInt32(1);
                            var countryName = countryNames.ContainsKey(countryCode)
                                ? countryNames[countryCode]
                                : countryCode;

                            labels.Add(countryName);
                            data.Add(pcCount);
                        }
                    }

                    var backgroundColors = new List<string>
                    {
                        "#ed1b2d", "#ff6b6b", "#ff8787", "#ffa8a8",
                        "#ffc9c9", "#ffd8d8", "#fff0f0", "#ffc2c2", "#ff9999"
                    };

                    model.CountryChartData = new ChartViewModel
                    {
                        Labels = labels,
                        Data = data,
                        BackgroundColors = backgroundColors.Take(labels.Count).ToList()
                    };
                }

                // 3. Top 5 users
                using (var command = new SqlCommand(@"
                    SELECT TOP 5 
                        ISNULL(displayName, [user]) as UserName,
                        COUNT(*) as PCCount
                    FROM dbo.LookUp
                    WHERE [user] IS NOT NULL
                    GROUP BY displayName, [user]
                    ORDER BY PCCount DESC", connection))
                {
                    var labels = new List<string>();
                    var data = new List<int>();

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            labels.Add(reader.GetString(0));
                            data.Add(reader.GetInt32(1));
                        }
                    }

                    model.TopUsersChartData = new ChartViewModel
                    {
                        Labels = labels,
                        Data = data
                    };
                }
            }
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"Erreur lors de la récupération des statistiques: {ex.Message}";
        }

        ViewBag.CountryChartData = Newtonsoft.Json.JsonConvert.SerializeObject(model.CountryChartData);
        ViewBag.TopUsersChartData = Newtonsoft.Json.JsonConvert.SerializeObject(model.TopUsersChartData);

        return View(model);
    }

    public ActionResult Table()
    {
        var computers = new List<ComputerInfo>();
        _isConnected = false;

        try
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                _isConnected = true;
                ViewBag.ConnectionStatus = true;

                using (var command = new SqlCommand(@"
                SELECT [name], [user], [score]
                FROM dbo.LookUp 
                ORDER BY [name]", connection))
                {
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            computers.Add(new ComputerInfo // Changé Computer en ComputerInfo
                            {
                                Name = reader["name"]?.ToString() ?? string.Empty,
                                User = reader["user"]?.ToString() ?? string.Empty,
                                Score = reader["score"]?.ToString() ?? string.Empty
                            });
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"Erreur: {ex.Message}";
            ViewBag.ConnectionStatus = false;
        }

        return View(computers);
    }


    [Authorize]
    [HttpPost]
    public JsonResult UpdateDatabase()
    {
        try
        {
            string programPath = Server.MapPath("~/App_Data/ModulaireConsole.exe");
            string configSource = Server.MapPath("~/App_Data/config.json");
            var workingDirectory = Path.GetDirectoryName(programPath);

            using (var process = new Process())
            {
                process.StartInfo = new ProcessStartInfo
                {
                    FileName = programPath,
                    WorkingDirectory = workingDirectory,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    Arguments = $"\"{configSource}\""
                };

                var output = new StringBuilder();
                var error = new StringBuilder();

                process.OutputDataReceived += (s, e) => { if (e.Data != null) output.AppendLine(e.Data); };
                process.ErrorDataReceived += (s, e) => { if (e.Data != null) error.AppendLine(e.Data); };

                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                process.WaitForExit();

                return process.ExitCode == 0
                    ? Json(new { success = true, message = "Mise à jour réussie" })
                    : Json(new { success = false, message = $"Erreur: Code {process.ExitCode}\nOutput: {output}\nError: {error}" });
            }
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = $"Erreur: {ex.Message}" });
        }
    }

    [HttpGet]
    public ActionResult Search(string pcName, string userName)
    {
        if (string.IsNullOrEmpty(pcName) && string.IsNullOrEmpty(userName))
            return View("Index", new SearchResultViewModel());

        var result = new SearchResultViewModel { PcName = pcName, UserName = userName };

        try
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();

                string whereClause = "";
                var parameters = new List<SqlParameter>();

                if (!string.IsNullOrEmpty(pcName))
                {
                    var searchTerm = $"%{ExtractSixDigits(StandardizePCName(pcName))}%";
                    whereClause += "[name] LIKE @SearchPC";
                    parameters.Add(new SqlParameter("@SearchPC", searchTerm));
                }

                if (!string.IsNullOrEmpty(userName))
                {
                    if (!string.IsNullOrEmpty(whereClause))
                        whereClause += " OR ";

                    whereClause += "([user] LIKE @SearchUser OR [displayName] LIKE @SearchUser)";
                    parameters.Add(new SqlParameter("@SearchUser", $"%{userName.Trim()}%"));
                }

                using (var command = new SqlCommand($@"
                WITH RankedUsers AS (
                    SELECT 
                        [name],
                        [user],
                        [displayName],
                        [score],
                        [dataSources],
                        ROW_NUMBER() OVER (ORDER BY [score] DESC) as classement
                    FROM dbo.LookUp 
                    WHERE {whereClause}
                )
                SELECT TOP 10 *
                FROM RankedUsers
                ORDER BY [score] DESC", connection))
                {
                    foreach (var param in parameters)
                    {
                        command.Parameters.Add(param);
                    }

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var dataSources = reader["dataSources"]?.ToString();
                            var computer = new ComputerInfo // Changé de Computer à ComputerInfo
                            {
                                Name = reader["name"].ToString(),
                                User = reader["user"].ToString(),
                                DisplayName = reader["displayName"]?.ToString(),
                                Score = reader["score"].ToString(),
                                Classement = reader["classement"].ToString(),
                                DataSources = !string.IsNullOrEmpty(dataSources)
                                    ? dataSources.Split(',').Select(s => s.Trim()).ToList()
                                    : new List<string>()
                            };
                            result.Users.Add(computer);
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"Erreur de recherche: {ex.Message}";
        }

        return View("Index", result);
    }



    [HandleError]
    public ActionResult Error()
    {
        return View();
    }
}