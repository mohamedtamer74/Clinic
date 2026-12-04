

namespace Clinic.Domain.Entities
{
    public class ExcptionLog
    {
        public int Id { get; set; }
        public string? RequestGuid { get; set; }
        public string? IPAddress { get; set; }
        public string? Method { get; set; }
        public string? Path { get; set; }
        public string? ExceptionMessage { get; set; }
        public string? StackTrace { get; set; }
        public DateTime Timestamp { get; set; }
    }
}