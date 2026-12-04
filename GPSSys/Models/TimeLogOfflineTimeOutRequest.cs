namespace GPSSys.Models
{
    public class TimeLogOfflineTimeOutRequest
    {
        public string IdNum { get; set; }

        public DateTime DateTime { get; set; }

        public double OutLatitude { get; set; }

        public double OutLongitude { get; set; }

        public string? Photo { get; set; }

        public bool IsOfficialBusiness { get; set; }
        public string? OfficialBusinessReason { get; set; }

    }
}