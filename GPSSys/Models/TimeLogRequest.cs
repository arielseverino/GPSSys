namespace GPSSys.Models
{
    public class TimeLogRequest
    {
        public string IdNum { get; set; }
        public double InLatitude { get; set; }
        public double InLongitude { get; set; }
        public double OutLatitude { get; set; }
        public double OutLongitude { get; set; }
        public string? Photo { get; set; }
        public bool IsOfficialBusiness { get; set; }
        public string? OfficialBusinessReason { get; set; }

    }
}
