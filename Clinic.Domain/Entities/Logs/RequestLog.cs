

namespace Clinic.Domain.Entities
{
    public class RequestLog
    {
        public int Id { get; set; }
        public string? RequestGuid { get; set; }
        public string? Method { get; set; }
        public string? URL { get; set; }
        public string? Headers { get; set; }
        public string? Querystring { get; set; }
        public string? Body { get; set; }
        public DateTime Time { get; set; }
    }
}
