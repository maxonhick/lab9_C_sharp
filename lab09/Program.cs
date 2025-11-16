using MyLogger;
using System.Text.Json;

/// <summary>
/// Represent stock data structure with average pric calculation
/// </summary>
public class StockData
{
    /// <summary>
    /// Stock ticker symbol
    /// </summary>
    public string Ticker { get; set; }

    /// <summary>
    /// Calculated average price for the year
    /// </summary>
    public double AveragePrice { get; set; }

    public override string ToString()
    {
        return $"Ticker: {Ticker}, Average price: {AveragePrice:F2}";
    }
}

/// <summary>
/// Service for retrieving stock data from MarketData API
/// </summary>
public class StockService
{
    /// <summary>
    /// HttpClient for API requests
    /// </summary>
    private readonly HttpClient _httpClient;

    /// <summary>
    /// Logger for event recording
    /// </summary>
    private readonly Logger _logger;

    /// <summary>
    /// API key for MarketData access
    /// </summary>
    private readonly string _apiKey;

    /// <summary>
    /// Initializes a new instance of StockService
    /// </summary>
    /// <param name="httpClient">HTTP client for API requests</param>
    /// <param name="logger">Logger for event recording</param>
    /// <param name="apiKey">API key for MarketData access</param>
    public StockService(HttpClient httpClient, Logger logger, string apiKey)
    {
        _httpClient = httpClient;
        _logger = logger;
        _apiKey = apiKey;
    }

    /// <summary>
    /// Retrieves stock data for specified ticker and calculates average price
    /// </summary>
    /// <param name="ticker">Stock ticker symbol</param>
    /// <returns>StockData object woth calculated average price or null if error occurs</returns>
    public async Task<StockData?> GetStockDataAsync(string ticker)
    {
        try
        {
            string fromDate = DateTime.Now.AddDays(-360).ToString("yyyy-MM-dd");
            string toDate = DateTime.Now.ToString("yyyy-MM-dd");

            string url = $"https://api.marketdata.app/v1/stocks/candles/D/{ticker}?from={fromDate}&to={toDate}&token={_apiKey}";

            _logger.Info($"Request stock data for {ticker} from {fromDate} to {toDate}");

            HttpResponseMessage response = await _httpClient.GetAsync(url);

            if (response.IsSuccessStatusCode)
            {
                string json = await response.Content.ReadAsStringAsync();
                using JsonDocument doc = JsonDocument.Parse(json);
                JsonElement root = doc.RootElement;

                if (root.TryGetProperty("c", out JsonElement closePrises) &&
                    root.TryGetProperty("h", out JsonElement highPrices) &&
                    root.TryGetProperty("l", out JsonElement lowPrices) &&
                    closePrises.GetArrayLength() > 0)
                {
                    double sum = 0;
                    int count = 0;
                    int dataPoints = closePrises.GetArrayLength();

                    for (int i = 0; i < dataPoints; i++)
                    {
                        sum += (highPrices[i].GetDouble() - lowPrices[i].GetDouble()) / 2;
                        count++;
                    }

                    var stockData = new StockData
                    {
                        Ticker = ticker,
                        AveragePrice = sum / count
                    };

                    _logger.Info($"Successfully calculated average price for {ticker} = {(sum / count):F2} based on {count} days");
                    return stockData;
                }
                else
                {
                    _logger.Warning($"No valid data found for ticker {ticker}");
                    return null;
                }
            }
            else
            {
                _logger.Warning($"API returned error for {ticker}: {response.StatusCode}");
                return null;
            }
        }
        catch (Exception ex)
        {
            _logger.Error(ex, $"Error retrieving stock data for {ticker}");
            return null;
        }
    }
}

/// <summary>
/// Main program class for collecting and analyzing stock data
/// </summary>
public class Program
{
    /// <summary>
    /// Losk object for thread-safe file operations
    /// </summary>
    private static readonly object _fileLock = new object();

    /// <summary>
    /// Main antry point of the application
    /// </summary>
    /// <returns></returns>
    private static async Task Main()
    {
        var logger = new Logger(new LoggerConfig
        {
            WriteToConsole = true,
            WriteToFile = true,
            LogFilePath = $"stock_prices_{DateTime.Now:yyyy-MM-dd_hh.mm.ss}.log",
            MinLogLevel = LogLevel.DEBUG
        });

        logger.Info("Starting Lab09 - stock price analysis");

        try
        {
            string apiKey = "ZHVlRHFJT2Z5QUhXZVMwUjhrSUs0WFBWZ2oxS3JXR2EtNTFDb1RZa194WT0";
            
            if (!File.Exists("ticker.txt"))
            {
                logger.Error("File 'ticker.txt' not found");
                return;
            }

            string[] tickers = File.ReadAllLines("ticker.txt");
            logger.Info($"Loaded {tickers.Length} tickers from file");

            HttpClient httpClient = new HttpClient();
            StockService stockService = new StockService(httpClient, logger, apiKey);

            List<Task<StockData?>> tasks = new List<Task<StockData?>>();

            foreach (string ticker in tickers)
            {
                if (!string.IsNullOrEmpty(ticker))
                {
                    tasks.Add(stockService.GetStockDataAsync(ticker.Trim()));

                    if (tasks.Count < tickers.Length)
                    {
                        await Task.Delay(20);
                    }
                }
            }

            logger.Info($"Started {tasks.Count} parallel tasks for stock data retrieval");

            StockData?[] results = await Task.WhenAll(tasks);
            logger.Info("All stock data retrieval tasks completed");

            int successCount = 0;
            string outputFile = $"stock_averages_{DateTime.Now:yyyy-MM-dd_hh.mm.ss}.txt";

            foreach (var result in results)
            {
                if (result != null)
                {
                    string line = $"{result.Ticker}:{result.AveragePrice:F2}\n";

                    lock (_fileLock)
                    {
                        File.AppendAllText(outputFile, line);
                    }

                    logger.Info($"Write to file ticker:{result.Ticker}");
                    successCount++;
                }
            }

            logger.Info($"Stock price analysis completed. Successfully processed {successCount} out of {tasks.Count} tickers");
        }
        catch (Exception ex)
        {
            logger.Error(ex, "Unexpected error in main application");
        }
        finally
        {
            logger.Info("lab09 finished");
        }
    }
}