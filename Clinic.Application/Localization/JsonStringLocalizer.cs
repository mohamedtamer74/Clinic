using Microsoft.Extensions.Caching.Distributed;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Text;

namespace Clinic.Application.Localization
{
    public class JsonStringLocalizer : IStringLocalizer
    {
        private readonly IDistributedCache _cache;
        public JsonStringLocalizer(IDistributedCache cache)
        {
            _cache = cache;
        }

        public LocalizedString this[string name]
        {
            get
            {
                var value = GetString(name);
                return new LocalizedString(name, value);
            }
        }

        public LocalizedString this[string name, params object[] arguments]
        {
            get
            {
                var actualValue = this[name];
                return !actualValue.ResourceNotFound
                    ? new LocalizedString(name, string.Format(actualValue.Value, arguments))
                    : actualValue;
            }
        }

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures)
        {
            throw new NotImplementedException();
        }

        private string GetString(string key)
        {
            //var filePath = $"Resources/{Thread.CurrentThread.CurrentCulture.Name}.json";
            var filePath = $"./wwwroot/assets/json/locales/{Thread.CurrentThread.CurrentCulture.Name}.json";
            var fullFilePath = Path.GetFullPath(filePath);

            if (File.Exists(fullFilePath))
            {
                var cacheKey = $"locale_{Thread.CurrentThread.CurrentCulture.Name}_{key}";
                var cacheValue = _cache.GetString(cacheKey);

                if (!string.IsNullOrEmpty(cacheValue))
                    return cacheValue;

                //  var result = GetOrInsertValueInJSON(key, fullFilePath);
                var result = GetValueFromJSON(key, fullFilePath);

                if (!string.IsNullOrEmpty(result))
                    _cache.SetString(cacheKey, result);

                return result;
            }

            return string.Empty;
        }

        private string GetValueFromJSON(string propertyName, string filePath)
        {
            if (string.IsNullOrEmpty(propertyName) || string.IsNullOrEmpty(filePath))
                return string.Empty;

            JObject jsonObject;
            using (FileStream stream = new(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (StreamReader streamReader = new(stream))
            using (JsonTextReader reader = new(streamReader))
            {
                jsonObject = JObject.Load(reader);
            }

            // Traverse the JSON to find the requested property
            var propertyPath = propertyName.Split('.');
            JToken currentToken = jsonObject;

            foreach (var part in propertyPath)
            {
                if (currentToken[part] == null)
                {
                    return string.Empty; // Key not found
                }

                currentToken = currentToken[part];
            }

            return currentToken?.ToString() ?? string.Empty; // Return the found value or empty string

        }

        #region For Develop Only
        //private string GetOrInsertValueInJSON(string propertyName, string filePath)
        //{
        //    if (string.IsNullOrEmpty(propertyName) || string.IsNullOrEmpty(filePath))
        //        return string.Empty;

        //    JObject jsonObject = LoadJsonFile(filePath);

        //    // Traverse the JSON structure to find or create the requested property
        //    var propertyPath = propertyName.Split('.');
        //    JToken currentToken = jsonObject;

        //    for (int i = 0; i < propertyPath.Length; i++)
        //    {
        //        var part = propertyPath[i];

        //        if (currentToken[part] == null)
        //        {
        //            // If last part, insert an empty string; otherwise, create a new JObject
        //            currentToken[part] = i == propertyPath.Length - 1 ? JValue.CreateString(string.Empty) : new JObject();
        //        }

        //        currentToken = currentToken[part];
        //    }

        //    // Save the updated JSON back to the file
        //    SaveJsonFile(jsonObject, filePath);

        //    return currentToken.ToString(); // Return the found or inserted value
        //}

        //private JObject LoadJsonFile(string filePath)
        //{
        //    try
        //    {
        //        using (FileStream stream = new(filePath, FileMode.OpenOrCreate, FileAccess.Read, FileShare.None))
        //        using (StreamReader streamReader = new(stream))
        //        using (JsonTextReader reader = new(streamReader))
        //        {
        //            return JObject.Load(reader);
        //        }
        //    }
        //    catch (JsonReaderException ex)
        //    {
        //        Console.WriteLine($"Error reading JSON file: {ex.Message}");
        //        // If the file is empty or invalid, initialize a new JObject
        //        return new JObject();
        //    }
        //    catch (IOException ex)
        //    {
        //        Console.WriteLine($"I/O Error: {ex.Message}");
        //        return new JObject();
        //    }
        //}

        //private void SaveJsonFile(JObject jsonObject, string filePath)
        //{
        //    try
        //    {
        //        using (StreamWriter writer = new(filePath, false))
        //        using (JsonTextWriter jsonWriter = new(writer))
        //        {
        //            jsonObject.WriteTo(jsonWriter);
        //        }
        //    }
        //    catch (IOException ex)
        //    {
        //        Console.WriteLine($"Failed to save JSON file: {ex.Message}");
        //    }
        //}
        #endregion
    }
}
