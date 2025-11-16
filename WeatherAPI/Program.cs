using MyLogger;
using System.Text.Json;

namespace WeatherAPI
{
    /// <summary>
    /// Represent city data structure with coordinates
    /// </summary>
    public struct City
    {
        /// <summary>
        /// City name
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Latitude coordinate
        /// </summary>
        public double Lat { get; set; }

        /// <summary>
        /// Longitude coordinate
        /// </summary>
        public double Lon { get; set; }
    }

    /// <summary>
    /// Represents weather data structure
    /// </summary>
    public struct Weather
    {
        /// <summary>
        /// Country name
        /// </summary>
        public string Country { get; set; }
        /// <summary>
        /// City name
        /// </summary>
        public string Name { get; set; }
        /// <summary>
        /// Temperature in Celsius
        /// </summary>
        public double Temp { get; set; }
        /// <summary>
        /// Weather condition description
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// Returns string representation of Weather object
        /// </summary>
        /// <returns>Formatted string with weather data</returns>
        public override string ToString()
        {
            return $"Country: {Country}, City: {Name}, Temp: {Temp:F1}°C, Description: {Description}";
        }
    }

    /// <summary>
    /// Service for retrieving weather data from OpenWeatherMap API
    /// </summary>
    public class WeatherService
    {
        /// <summary>
        /// HttpClient to server
        /// </summary>
        private readonly HttpClient _httpClient;
        /// <summary>
        /// Logger to log information
        /// </summary>
        private readonly Logger _logger;
        /// <summary>
        /// API key to connect to web site
        /// </summary>
        private readonly string _apiKey;

        /// <summary>
        /// Initializes a new instance of WeatherService
        /// </summary>
        /// <param name="httpClient">HTTP client for API requests</param>
        /// <param name="logger">Logger for event recording</param>
        /// <param name="apiKey">API key for OpenWeatherMap access</param>
        public WeatherService(HttpClient httpClient, Logger logger, string apiKey)
        {
            _httpClient = httpClient;
            _logger = logger;
            _apiKey = apiKey;
        }

        /// <summary>
        /// Retrieves weather data for specified coordinates
        /// </summary>
        /// <param name="lat">Latitude coordinate</param>
        /// <param name="lon">Longitude coordinate</param>
        /// <returns>Weather object with weather data or null if error occurs</returns>
        public async Task<Weather?> GetWeatherAsync(double lat, double lon)
        {
            try
            {
                string url = $"https://api.openweathermap.org/data/2.5/weather?lat={lat}&lon={lon}&appid={_apiKey}&units=metric";
                _logger.Info($"Response for coordinate lat={lat}, lon={lon}");

                HttpResponseMessage message = await _httpClient.GetAsync(url);

                if (message.IsSuccessStatusCode)
                {
                    string json = await message.Content.ReadAsStringAsync();
                    using JsonDocument doc = JsonDocument.Parse(json);

                    JsonElement root = doc.RootElement;

                    if (root.TryGetProperty("sys", out JsonElement sys) && sys.TryGetProperty("country", out JsonElement countryElem) &&
                        root.TryGetProperty("name", out JsonElement nameElem))
                    {
                        string? country = countryElem.GetString();
                        string? name = nameElem.GetString();

                        if (!string.IsNullOrEmpty(country) && !string.IsNullOrEmpty(name))
                        {
                            double temp = root.GetProperty("main").GetProperty("temp").GetDouble();
                            string description = root.GetProperty("weather")[0].GetProperty("description").GetString()!;

                            Weather weather = new Weather
                            {
                                Country = country,
                                Name = name,
                                Temp = temp,
                                Description = description
                            };


                            _logger.Info($"Data received successfully: {weather}");
                            return weather;
                        }
                    }

                    _logger.Warning($"Incomplete data for coordinates lat={lat}, lon={lon}");
                    return null;
                }
                else
                {
                    _logger.Warning($"API Error: {message.StatusCode} for coordinates lat={lat}, lon={lon}");
                    return null;
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, $"Error when getting the weather for coordinates lat={lat}, lon={lon}");
                return null;
            }
        }
    }

    /// <summary>
    /// Program entry point
    /// </summary>
    public static class Program
    {
        /// <summary>
        /// The main entry point for the application
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Form1());
        }
    }
}