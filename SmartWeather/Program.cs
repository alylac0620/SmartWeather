
using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Globalization;
using System.Threading.Tasks;

class Program
{
    static async Task Main()
    {
        Console.WriteLine("========================================");
        Console.WriteLine("     SMART OUTDOOR ACTIVITY PLANNER");
        Console.WriteLine("========================================");

        Location[] locations =
        {
            new Location("Norman, Oklahoma", 35.22, -97.44),
            new Location("Dallas, Texas", 32.78, -96.80),
            new Location("Denver, Colorado", 39.74, -104.99)
        };

        using HttpClient client = new HttpClient();

        bool runAgain = true;

        while (runAgain)
        {
            //Select a location

            Console.WriteLine("\nSelect a location:");

            for (int i = 0; i < locations.Length; i++)
            {
                Console.WriteLine($"{i + 1}. {locations[i].Name}");
            }

            int choice = ReadInt("Enter your choice: ", 1, locations.Length);

            Location selectedLocation = locations[choice - 1];

            //Enter activity

            Console.Write("\nEnter your outdoor activity: ");
            string activity = Console.ReadLine();

            while (activity.Trim() == "")
            {
                Console.Write("Please enter an activity: ");
                activity = Console.ReadLine();
            }

            //Enter weather preferences

            Console.WriteLine("\nEnter your weather preferences:");

            double minTemp = ReadDouble(
                "Preferred minimum temperature (F): ", 0, 120);

            double maxTemp = ReadDouble(
                "Preferred maximum temperature (F): ", 0, 120);

            while (maxTemp <= minTemp)
            {
                Console.WriteLine("Maximum temperature must be greater than minimum.");
                maxTemp = ReadDouble(
                    "Enter maximum temperature again (F): ", 0, 120);
            }

            int maxRain = ReadInt(
                "Maximum precipitation probability (%): ", 0, 100);

            double maxWind = ReadDouble(
                "Maximum wind speed (mph): ", 0, 150);

            //Retrieve weather data

            Console.WriteLine("\nRetrieving weather forecast...");

            string url =
                "https://api.open-meteo.com/v1/forecast?" +
                $"latitude={selectedLocation.Latitude.ToString(CultureInfo.InvariantCulture)}" +
                $"&longitude={selectedLocation.Longitude.ToString(CultureInfo.InvariantCulture)}" +
                "&daily=temperature_2m_max,temperature_2m_min," +
                "precipitation_probability_max,wind_speed_10m_max" +
                "&temperature_unit=fahrenheit" +
                "&wind_speed_unit=mph" +
                "&timezone=America%2FChicago" +
                "&forecast_days=7";

            try
            {
                string json = await client.GetStringAsync(url);

                WeatherResponse? report =
                    JsonSerializer.Deserialize<WeatherResponse>(
                        json,
                        new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        });

                if (report == null || report.Daily == null)
                {
                    Console.WriteLine("Weather data could not be retrieved.");
                    continue;
                }

                // Extract JSON information into arrays

                string[] dates = report.Daily.Time;
                double[] highs = report.Daily.MaxTemperatures;
                double[] lows = report.Daily.MinTemperatures;
                int[] rain = report.Daily.Precipitation;
                double[] wind = report.Daily.WindSpeeds;

                if (dates.Length == 0 ||
                    highs.Length != dates.Length ||
                    lows.Length != dates.Length ||
                    rain.Length != dates.Length ||
                    wind.Length != dates.Length)
                {
                    Console.WriteLine("Weather data is incomplete.");
                    continue;
                }

                //Create an array of DailyWeather objects

                DailyWeather[] forecasts =
                    new DailyWeather[dates.Length];

                int recommendedCount = 0;
                int acceptableCount = 0;
                int notRecommendedCount = 0;

                for (int i = 0; i < dates.Length; i++)
                {
                    forecasts[i] = new DailyWeather(
                        dates[i],
                        highs[i],
                        lows[i],
                        rain[i],
                        wind[i]);

                    forecasts[i].Evaluate(
                        minTemp, maxTemp, maxRain, maxWind);

                    if (forecasts[i].Recommendation == "Recommended")
                    {
                        recommendedCount++;
                    }
                    else if (forecasts[i].Recommendation == "Acceptable")
                    {
                        acceptableCount++;
                    }
                    else
                    {
                        notRecommendedCount++;
                    }
                }

                //Display recommendation report

                StringBuilder output = new StringBuilder();

                output.AppendLine("\n========================================");
                output.AppendLine("         RECOMMENDATION REPORT");
                output.AppendLine("========================================");

                output.AppendLine($"Location: {selectedLocation.Name}");
                output.AppendLine($"Activity: {activity}");

                output.AppendLine("\nYour Preferences:");
                output.AppendLine($"Temperature: {minTemp:F1} - {maxTemp:F1} F");
                output.AppendLine($"Maximum Rain: {maxRain}%");
                output.AppendLine($"Maximum Wind: {maxWind:F1} mph");

                output.AppendLine("\nDaily Weather Forecast:");

                output.AppendLine(
                    "Date         High/Low(F)    Rain(%)   Wind(mph)   Result");

                output.AppendLine(
                    "----------------------------------------------------------");

                foreach (DailyWeather day in forecasts)
                {
                    output.AppendLine(
                        $"{day.Date,-12} {day.HighTemperature,5:F1}/" +
                        $"{day.LowTemperature,-5:F1} " +
                        $"{day.Precipitation,7} " +
                        $"{day.WindSpeed,10:F1}   " +
                        $"{day.Recommendation}");
                }

                output.AppendLine("\nRecommendation Summary:");
                output.AppendLine($"Recommended: {recommendedCount} days");
                output.AppendLine($"Acceptable: {acceptableCount} days");
                output.AppendLine($"Not Recommended: {notRecommendedCount} days");

                output.AppendLine("\nReasons for Each Recommendation:");

                foreach (DailyWeather day in forecasts)
                {
                    output.AppendLine(
                        $"{day.Date}: {day.Recommendation} - {day.Reason}");
                }

                output.AppendLine("\nWeather Data Provider: Open-Meteo");

                Console.WriteLine(output.ToString());

                //Save report to a text file

                Console.Write("\nWould you like to save this report? (Y/N): ");

                string saveChoice = Console.ReadLine() ?? "";

                if (saveChoice.ToUpper() == "Y")
                {
                    string fileName = "WeatherReport.txt";

                    System.IO.File.WriteAllText(
                        fileName, output.ToString());

                    Console.WriteLine(
                        $"Report saved to {fileName}.");
                }

            }
            catch (HttpRequestException)
            {
                Console.WriteLine(
                    "Unable to connect to the weather API. Check your internet connection.");
            }
            catch (JsonException)
            {
                Console.WriteLine(
                    "Unable to read the weather data.");
            }

            //Ask whether the user wants to continue

            Console.Write("\nWould you like to evaluate another activity? (Y/N): ");

            string answer = Console.ReadLine() ?? "";

            if (answer.ToUpper() != "Y")
            {
                runAgain = false;
            }
        }

        Console.WriteLine("\nThank you for using the Outdoor Activity Planner!");
        Console.WriteLine("Weather data provider: Open-Meteo");
    }

    // Method for whole number input

    static int ReadInt(string message, int min, int max)
    {
        Console.Write(message);

        int number = Convert.ToInt32(Console.ReadLine());

        while (number < min || number > max)
        {
            Console.WriteLine($"Please enter a number between {min} and {max}.");
            Console.Write(message);
            number = Convert.ToInt32(Console.ReadLine());
        }

        return number;
    }

    // Method for decimal number input

    static double ReadDouble(string message, double min, double max)
    {
        Console.Write(message);

        double number = Convert.ToDouble(Console.ReadLine());

        while (number < min || number > max)
        {
            Console.WriteLine($"Please enter a number between {min} and {max}.");
            Console.Write(message);
            number = Convert.ToDouble(Console.ReadLine());
        }

        return number;
    }
}

// LOCATION CLASS

class Location
{
    public string Name { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }

    public Location(string name, double latitude, double longitude)
    {
        Name = name;
        Latitude = latitude;
        Longitude = longitude;
    }
}

// DAILY WEATHER CLASS

class DailyWeather
{
    public string Date { get; set; }
    public double HighTemperature { get; set; }
    public double LowTemperature { get; set; }
    public int Precipitation { get; set; }
    public double WindSpeed { get; set; }

    public string Recommendation { get; set; }
    public string Reason { get; set; }

    public DailyWeather(
        string date,
        double highTemperature,
        double lowTemperature,
        int precipitation,
        double windSpeed)
    {
        Date = date;
        HighTemperature = highTemperature;
        LowTemperature = lowTemperature;
        Precipitation = precipitation;
        WindSpeed = windSpeed;

        Recommendation = "";
        Reason = "";
    }

    // Evaluate weather conditions

    public void Evaluate(
        double minTemp,
        double maxTemp,
        int maxRain,
        double maxWind)
    {
        bool temperatureGood =
            HighTemperature >= minTemp &&
            LowTemperature <= maxTemp;

        bool temperatureAcceptable =
            HighTemperature >= minTemp - 5 &&
            LowTemperature <= maxTemp + 5;

        bool rainGood = Precipitation <= maxRain;

        bool windGood = WindSpeed <= maxWind;

        bool rainAcceptable =
            Precipitation <= Math.Min(100, maxRain + 20);

        bool windAcceptable = WindSpeed <= maxWind + 5;

        // Recommended

        if (temperatureGood && rainGood && windGood)
        {
            Recommendation = "Recommended";
            Reason = "Temperature, precipitation, and wind are within your preferences.";
        }

        // Not Recommended

        else if (!temperatureAcceptable ||
                 !rainAcceptable ||
                 !windAcceptable)
        {
            Recommendation = "Not Recommended";

            if (!temperatureAcceptable)
            {
                Reason = "Temperature is outside your acceptable range.";
            }
            else if (!rainAcceptable)
            {
                Reason = "Precipitation probability is too high.";
            }
            else
            {
                Reason = "Wind speed is too high.";
            }
        }

        // Acceptable

        else
        {
            Recommendation = "Acceptable";

            if (!temperatureGood)
            {
                Reason = "Temperature is slightly outside your preferred range.";
            }
            else if (!rainGood || !windGood)
            {
                Reason = "Weather conditions slightly exceed your preferences.";
            }
        }
    }
}

// JSON RESPONSE CLASSES

class WeatherResponse
{
    [JsonPropertyName("daily")]
    public DailyForecastData? Daily { get; set; }
}

class DailyForecastData
{
    [JsonPropertyName("time")]
    public string[] Time { get; set; } = Array.Empty<string>();

    [JsonPropertyName("temperature_2m_max")]
    public double[] MaxTemperatures { get; set; } = Array.Empty<double>();

    [JsonPropertyName("temperature_2m_min")]
    public double[] MinTemperatures { get; set; } = Array.Empty<double>();

    [JsonPropertyName("precipitation_probability_max")]
    public int[] Precipitation { get; set; } = Array.Empty<int>();

    [JsonPropertyName("wind_speed_10m_max")]
    public double[] WindSpeeds { get; set; } = Array.Empty<double>();
}
