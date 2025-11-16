using MyLogger;
using System.Runtime.CompilerServices;

namespace WeatherAPI
{
    /// <summary>
    /// Main form for weather application
    /// </summary>
    public partial class Form1 : Form
    {
        private ComboBox cityComboBox;
        private Button getWeatherButton;
        private TextBox resultTextBox;
        private HttpClient httpClient;
        private Logger logger;
        private string apiKey = "my_api_key";
        private List<City> cities;
        private WeatherService weatherService;

        /// <summary>
        /// Initialize a new instance of Form1
        /// </summary>
        public Form1()
        {
            InitializeComponent();
            InitializeApplication();
        }

        /// <summary>
        /// Initialize application components and services
        /// </summary>
        private void InitializeApplication()
        {
            logger = new Logger(new LoggerConfig
            {
                WriteToConsole = true,
                WriteToFile = true,
                LogFilePath = $"weather_app_{DateTime.Now:yyyyMMdd_HHmmss}.log",
                MinLogLevel = LogLevel.DEBUG
            });

            logger.Info("Weather applicationstarted");

            httpClient = new HttpClient();
            weatherService = new WeatherService(httpClient, logger, apiKey);
            LoadCities();
        }

        /// <summary>
        /// Initializes form components
        /// </summary>
        private void InitializeComponent()
        {
            this.cityComboBox = new ComboBox();
            this.getWeatherButton = new Button();
            this.resultTextBox = new TextBox();

            this.SuspendLayout();

            this.cityComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
            this.cityComboBox.Location = new System.Drawing.Point(20, 20);
            this.cityComboBox.Size = new System.Drawing.Size(200, 21);
            this.cityComboBox.SelectedIndexChanged += new EventHandler(this.CityCombobox_SelectedIndexChanged);

            this.getWeatherButton.Text = "Get weather";
            this.getWeatherButton.Location = new System.Drawing.Point(230, 20);
            this.getWeatherButton.Size = new System.Drawing.Size(100, 23);
            this.getWeatherButton.Click += new EventHandler(this.GetWeatherButton_Click);
            this.getWeatherButton.Enabled = false;

            this.resultTextBox.Multiline = true;
            this.resultTextBox.Location = new System.Drawing.Point(20, 60);
            this.resultTextBox.Size = new System.Drawing.Size(400, 200);
            this.resultTextBox.ScrollBars = ScrollBars.Vertical;
            this.resultTextBox.ReadOnly = true;

            this.ClientSize = new System.Drawing.Size(450, 280);
            this.Text = "Weather Application";
            this.Controls.Add(this.cityComboBox);
            this.Controls.Add(this.resultTextBox);
            this.Controls.Add(this.getWeatherButton);

            this.ResumeLayout(false);
        }

        /// <summary>
        /// Loads cities from file into ComboBox
        /// </summary>
        private void LoadCities()
        {
            try
            {
                cities = new List<City>();

                if (!File.Exists("city.txt"))
                {
                    logger.Error("File 'city.txt' not found");
                    MessageBox.Show("File 'city.txt' not found", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                string[] lines = File.ReadAllLines("city.txt");
                foreach (string line in lines)
                {
                    string[] parts = line.Split(new char[] {'\t', ','}, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length == 3)
                    {
                        cities.Add(new City
                        {
                            Name = parts[0],
                            Lat = double.Parse(parts[1].Replace('.', ',')),
                            Lon = double.Parse(parts[2].Replace('.', ','))
                        });
                        cityComboBox.Items.Add(parts[0]);
                    }
                }

                logger.Info($"Loaded {cities.Count} cities from file");
            }
            catch (Exception e)
            {
                logger.Error(e, "Error loading cities from file");
                MessageBox.Show($"Error loading cities: {e.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Handler city selection change event
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void CityCombobox_SelectedIndexChanged(object sender, EventArgs e)
        {
            getWeatherButton.Enabled = cityComboBox.SelectedIndex >= 0;
        }

        /// <summary>
        /// Handles get weather button click event
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private async void GetWeatherButton_Click(object sender, EventArgs e)
        {
            if (cityComboBox.SelectedItem == null)
            {
                MessageBox.Show("Select city", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            City selectedCity = cities[cityComboBox.SelectedIndex];
            getWeatherButton.Enabled = false;
            resultTextBox.Text = "Loading data...";

            logger.Info($"Requesting weather for city {selectedCity.Name}");

            try
            {
                Weather? weather = await weatherService.GetWeatherAsync(selectedCity.Lat, selectedCity.Lon);

                if (weather != null)
                {
                    string result = $"City: {weather.Value.Name}, {weather.Value.Country}\r\n" +
                        $"Temperature: {weather.Value.Temp:F1}C\r\n" +
                        $"Description: {weather.Value.Description}\r\n" +
                        $"Coordinates: {selectedCity.Lat:F2}, {selectedCity.Lon:F2}";
                    resultTextBox.Text = result;
                    logger.Info($"Weather data displayed for {selectedCity.Name}");
                }
                else
                {
                    resultTextBox.Text = "Couldn't get weather data";
                    logger.Warning($"Faild to get weather data for {selectedCity.Name}");
                }
            }
            catch (Exception ex)
            {
                resultTextBox.Text = $"Error: {ex.Message}";
                logger.Error(ex, $"Error getting weather for {selectedCity.Name}");
            }
            finally
            {
                getWeatherButton.Enabled = true;
            }
        }

        /// <summary>
        /// Handles form closing event
        /// </summary>
        /// <param name="e"></param>
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            logger.Info("Weather application closed");
            httpClient?.Dispose();
            base.OnFormClosing(e);
        }
    }
}
