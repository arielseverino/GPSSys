namespace GPSSys.Models
{
    public class TimeLogOfflineRequest
    {
        public string IdNum { get; set; }

        public DateTime DateTime { get; set; }

        public double InLatitude { get; set; }

        public double InLongitude { get; set; }

        public string? Photo { get; set; }
        public bool IsOfficialBusiness { get; set; }
        public string? OfficialBusinessReason { get; set; }

    }
}