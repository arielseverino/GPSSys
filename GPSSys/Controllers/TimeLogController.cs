using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using GPSSys.Models;
using System.Reflection;
using System;
using System.Data;

namespace GPSSys.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TimeLogController : ControllerBase
    {
        private readonly IConfiguration _config;

        private double GetDistance(double lat1, double lon1, double lat2, double lon2)
        {
            double R = 6371000; // meters
            double dLat = (lat2 - lat1) * Math.PI / 180;
            double dLon = (lon2 - lon1) * Math.PI / 180;

            lat1 = lat1 * Math.PI / 180;
            lat2 = lat2 * Math.PI / 180;

            double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                       Math.Sin(dLon / 2) * Math.Sin(dLon / 2) *
                       Math.Cos(lat1) * Math.Cos(lat2);

            double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
            return R * c;
        }

        public TimeLogController(IConfiguration config)
        {
            _config = config;
        }

        private void SaveOfficialBusinessRequest(
    string idNum,
    DateTime transactionDateTime,
    string transactionType,
    string reason,
    double latitude,
    double longitude,
    string? photo)
        {
            string connStr = _config.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();

                string sql = @"
            INSERT INTO dbo.OfficialBusinessRequest
            (
                IdNum,
                AttendanceDate,
                TransactionType,
                TransactionDateTime,
                Reason,
                Latitude,
                Longitude,
                Photo,
                Status
            )
            VALUES
            (
                @IdNum,
                @AttendanceDate,
                @TransactionType,
                @TransactionDateTime,
                @Reason,
                @Latitude,
                @Longitude,
                @Photo,
                'PENDING'
            )";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.Add("@IdNum", SqlDbType.NVarChar, 15).Value = idNum;
                    cmd.Parameters.Add("@AttendanceDate", SqlDbType.Date).Value = transactionDateTime.Date;
                    cmd.Parameters.Add("@TransactionType", SqlDbType.VarChar, 10).Value = transactionType;
                    cmd.Parameters.Add("@TransactionDateTime", SqlDbType.DateTime2).Value = transactionDateTime;
                    cmd.Parameters.Add("@Reason", SqlDbType.NVarChar, 500).Value = reason;
                    cmd.Parameters.Add("@Latitude", SqlDbType.Float).Value = latitude;
                    cmd.Parameters.Add("@Longitude", SqlDbType.Float).Value = longitude;
                    cmd.Parameters.Add("@Photo", SqlDbType.NVarChar, -1).Value =
                        (object?)photo ?? DBNull.Value;

                    cmd.ExecuteNonQuery();
                }
            }
        }

        [HttpPost("TimeIn")]
        public IActionResult TimeIn(TimeLogRequest request)
        {
            // OFFICIAL BUSINESS
            // Save request only. Do not update Attendance.
            if (request.IsOfficialBusiness)
            {
                if (string.IsNullOrWhiteSpace(request.OfficialBusinessReason))
                {
                    return BadRequest("Please provide the Official Business reason.");
                }

                DateTime transactionDateTime = DateTime.Now;

                SaveOfficialBusinessRequest(
                    request.IdNum,
                    transactionDateTime,
                    "TIMEIN",
                    request.OfficialBusinessReason,
                    request.InLatitude,
                    request.InLongitude,
                    request.Photo
                );

                return Ok(new
                {
                    Success = 1,
                    Message = "Official Business Time In submitted for approval.",
                    IdNum = request.IdNum,
                    DateIn = transactionDateTime.Date,
                    TimeIn = transactionDateTime.ToString("HH:mm"),
                    TimeOut = "",
                    InLatitude = request.InLatitude,
                    InLongitude = request.InLongitude
                });
            }

            // NORMAL TIME IN - EXISTING PROCESS
            string connStr = _config.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();

                SqlCommand cmd = new SqlCommand("sp_MobileTimeIn", conn);
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.Add("@IdNum", SqlDbType.VarChar).Value = request.IdNum;
                cmd.Parameters.Add("@InLatitude", SqlDbType.Float).Value = request.InLatitude;
                cmd.Parameters.Add("@InLongitude", SqlDbType.Float).Value = request.InLongitude;
                cmd.Parameters.Add("@InPhoto", SqlDbType.NVarChar).Value = request.Photo;

                SqlDataReader dr = cmd.ExecuteReader();

                if (dr.Read())
                {
                    return Ok(new
                    {
                        Success = Convert.ToInt32(dr["Success"]),
                        Message = dr["Message"].ToString(),
                        IdNum = dr["IdNum"].ToString(),
                        DateIn = dr["DateIn"],
                        TimeIn = dr["TimeIn1"].ToString(),
                        TimeOut = dr["TimeOut2"].ToString(),
                        InLatitude = dr["InLatitude"],
                        InLongitude = dr["InLongitude"],
                        OutLatitude = dr["OutLatitude"],
                        OutLongitude = dr["OutLongitude"]
                    });
                }

                return BadRequest("No data returned.");
            }
        }



        [HttpPost("TimeInOffline")]
        public IActionResult TimeInOffline(TimeLogOfflineRequest request)
        {
            // OFFICIAL BUSINESS - SAVE FOR APPROVAL ONLY
            if (request.IsOfficialBusiness)
            {
                if (string.IsNullOrWhiteSpace(request.OfficialBusinessReason))
                {
                    return BadRequest("Please provide the Official Business reason.");
                }

                SaveOfficialBusinessRequest(
                    request.IdNum,
                    request.DateTime,
                    "TIMEIN",
                    request.OfficialBusinessReason,
                    request.InLatitude,
                    request.InLongitude,
                    request.Photo
                );

                return Ok(new
                {
                    Success = 1,
                    Message = "Official Business Time In submitted for approval.",
                    IdNum = request.IdNum,
                    DateIn = request.DateTime.Date,
                    TimeIn = request.DateTime.ToString("HH:mm")
                });
            }

            // NORMAL OFFLINE TIME IN
            string connStr = _config.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();

                SqlCommand cmd = new SqlCommand("sp_MobileTimeInOffline", conn);
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.Add("@IdNum", SqlDbType.NVarChar, 15)
                    .Value = request.IdNum;

                cmd.Parameters.Add("@DateTime", SqlDbType.DateTime)
                    .Value = request.DateTime;

                cmd.Parameters.Add("@InLatitude", SqlDbType.Float)
                    .Value = request.InLatitude;

                cmd.Parameters.Add("@InLongitude", SqlDbType.Float)
                    .Value = request.InLongitude;

                cmd.Parameters.Add("@InPhoto", SqlDbType.NVarChar)
                    .Value = request.Photo ?? "";

                SqlDataReader dr = cmd.ExecuteReader();

                if (dr.Read())
                {
                    return Ok(new
                    {
                        Success = Convert.ToInt32(dr["Success"]),
                        Message = dr["Message"].ToString(),
                        IdNum = dr["IdNum"].ToString(),
                        DateIn = dr["DateIn"],
                        TimeIn = dr["TimeIn1"].ToString(),
                        TimeOut = dr["TimeOut2"].ToString(),
                        InLatitude = dr["InLatitude"],
                        InLongitude = dr["InLongitude"],
                        OutLatitude = dr["OutLatitude"],
                        OutLongitude = dr["OutLongitude"]
                    });
                }

                return BadRequest("No data returned.");
            }
        }



        [HttpPost("TimeOut")]
        public IActionResult TimeOut(TimeLogRequest request)
        {
            // OFFICIAL BUSINESS
            // Save request only. Do not update Attendance.
            if (request.IsOfficialBusiness)
            {
                if (string.IsNullOrWhiteSpace(request.OfficialBusinessReason))
                {
                    return BadRequest("Please provide the Official Business reason.");
                }

                DateTime transactionDateTime = DateTime.Now;

                SaveOfficialBusinessRequest(
                    request.IdNum,
                    transactionDateTime,
                    "TIMEOUT",
                    request.OfficialBusinessReason,
                    request.OutLatitude,
                    request.OutLongitude,
                    request.Photo
                );

                return Ok(new
                {
                    Success = 1,
                    Message = "Official Business Time Out submitted for approval.",
                    IdNum = request.IdNum,
                    DateIn = transactionDateTime.Date,
                    TimeIn = "",
                    TimeOut = transactionDateTime.ToString("HH:mm"),
                    OutLatitude = request.OutLatitude,
                    OutLongitude = request.OutLongitude
                });
            }

            // NORMAL TIME OUT - EXISTING PROCESS
            string connStr = _config.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();

                SqlCommand cmd = new SqlCommand("sp_MobileTimeOut", conn);
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.Add("@IdNum", SqlDbType.VarChar).Value = request.IdNum;
                cmd.Parameters.Add("@OutLatitude", SqlDbType.Float).Value = request.OutLatitude;
                cmd.Parameters.Add("@OutLongitude", SqlDbType.Float).Value = request.OutLongitude;
                cmd.Parameters.Add("@OutPhoto", SqlDbType.NVarChar).Value = request.Photo;

                SqlDataReader dr = cmd.ExecuteReader();

                if (dr.Read())
                {
                    return Ok(new
                    {
                        Success = Convert.ToInt32(dr["Success"]),
                        Message = dr["Message"].ToString(),
                        IdNum = dr["IdNum"].ToString(),
                        DateIn = dr["DateIn"],
                        TimeIn = dr["TimeIn1"].ToString(),
                        TimeOut = dr["TimeOut2"].ToString(),
                        InLatitude = dr["InLatitude"],
                        InLongitude = dr["InLongitude"],
                        OutLatitude = dr["OutLatitude"],
                        OutLongitude = dr["OutLongitude"]
                    });
                }

                return BadRequest("No data returned.");
            }
        }


        // GET DTR
        [HttpGet("{idnum}")]
        public IActionResult GetDTR(string idnum)
        {
            string connStr = _config.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();

                string sql = @"SELECT LogDate, TimeIn, TimeOut
                               FROM TimeLog
                               WHERE IdNum = @IdNum
                               ORDER BY LogDate DESC";

                SqlCommand cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@IdNum", idnum);

                SqlDataReader reader = cmd.ExecuteReader();

                List<object> logs = new List<object>();

                while (reader.Read())
                {
                    logs.Add(new
                    {
                        LogDate = reader["LogDate"],
                        TimeIn = reader["TimeIn"],
                        TimeOut = reader["TimeOut"]
                    });
                }

                return Ok(logs);
            }
        }

        /*
        [HttpGet("GetOfficeLocation")]
        public ActionResult<OfficeLocationDto> GetOfficeLocation()
        {
            var office = new OfficeLocationDto
            {
                Latitude = 14.512345m,
                Longitude = 120.998765m
            };

            return Ok(office);
        }
        */

        [HttpGet("GetOfficeLocation/{idNumber}")]
        public IActionResult GetOfficeLocation(string idNumber)
        {
            string connStr = _config.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();

                string sql = @"
            SELECT b.Latitude, b.Longitude, a.lastname, a.firstname, b.LocName
            FROM Personnel a
            INNER JOIN Location b
                ON a.LocCode = b.LocCode
            WHERE a.IdNum = @IdNum";

                SqlCommand cmd = new SqlCommand(sql, conn);

                cmd.Parameters.AddWithValue("@IdNum", idNumber);

                SqlDataReader reader = cmd.ExecuteReader();

                if (reader.Read())
                {
                    return Ok(new
                    {
                        latitude = reader["Latitude"],
                        longitude = reader["Longitude"],
                        firstname = reader["Firstname"].ToString(),
                        lastname = reader["Lastname"].ToString(),
                        locname = reader["LocName"].ToString()
                    });
                }
                else
                {
                    return NotFound(new
                    {
                        success = false,
                        message = "Employee or Department not found"
                    });
                }
            }
        }


        [HttpPost("TimeOutOffline")]
        public IActionResult TimeOutOffline(TimeLogOfflineTimeOutRequest request)
        {
            // OFFICIAL BUSINESS - SAVE FOR APPROVAL ONLY
            if (request.IsOfficialBusiness)
            {
                if (string.IsNullOrWhiteSpace(request.OfficialBusinessReason))
                {
                    return BadRequest("Please provide the Official Business reason.");
                }

                SaveOfficialBusinessRequest(
                    request.IdNum,
                    request.DateTime,
                    "TIMEOUT",
                    request.OfficialBusinessReason,
                    request.OutLatitude,
                    request.OutLongitude,
                    request.Photo
                );

                return Ok(new
                {
                    Success = 1,
                    Message = "Official Business Time Out submitted for approval.",
                    IdNum = request.IdNum,
                    DateIn = request.DateTime.Date,
                    TimeOut = request.DateTime.ToString("HH:mm")
                });
            }

            // NORMAL OFFLINE TIME OUT
            string connStr = _config.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();

                SqlCommand cmd = new SqlCommand(
                    "sp_MobileTimeOutOffline",
                    conn);

                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.Add("@IdNum", SqlDbType.NVarChar, 15)
                    .Value = request.IdNum;

                cmd.Parameters.Add("@DateTime", SqlDbType.DateTime)
                    .Value = request.DateTime;

                cmd.Parameters.Add("@OutLatitude", SqlDbType.Float)
                    .Value = request.OutLatitude;

                cmd.Parameters.Add("@OutLongitude", SqlDbType.Float)
                    .Value = request.OutLongitude;

                cmd.Parameters.Add("@OutPhoto", SqlDbType.NVarChar)
                    .Value = request.Photo ?? "";

                SqlDataReader dr = cmd.ExecuteReader();

                if (dr.Read())
                {
                    return Ok(new
                    {
                        Success = Convert.ToInt32(dr["Success"]),
                        Message = dr["Message"].ToString(),
                        IdNum = dr["IdNum"].ToString(),
                        DateIn = dr["DateIn"],
                        TimeIn = dr["TimeIn1"].ToString(),
                        TimeOut = dr["TimeOut2"].ToString(),
                        InLatitude = dr["InLatitude"],
                        InLongitude = dr["InLongitude"],
                        OutLatitude = dr["OutLatitude"],
                        OutLongitude = dr["OutLongitude"]
                    });
                }

                return BadRequest("No data returned.");
            }
        }







    }

}

    
