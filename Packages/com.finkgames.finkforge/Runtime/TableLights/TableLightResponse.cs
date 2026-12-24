namespace FinkForge
{
    /// <summary>Result of a table-light request. A status code of zero means no HTTP response was received.</summary>
    public sealed class TableLightResponse
    {
        public string Method { get; }
        public string Path { get; }
        public int StatusCode { get; }
        public bool Success { get; }
        public bool? Applied { get; }
        public string Message { get; }

        internal TableLightResponse(string method, string path, int statusCode, bool success, bool? applied, string message)
        {
            Method = method;
            Path = path;
            StatusCode = statusCode;
            Success = success;
            Applied = applied;
            Message = message;
        }
    }
}
