using Microsoft.AspNetCore.Mvc;
using System.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Data.SqlClient;


namespace GPSSys.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class LoginController : ControllerBase
    {
        private readonly IConfiguration _config;

        public LoginController(IConfiguration config)
        {
            _config = config;
        }

        [HttpPost]
        public IActionResult Login(LoginRequest request)
        {
            string connStr = _config.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();

                string sql = @"SELECT IdNum, Username, FirstName, LastName
                               FROM Personnel
                               WHERE Username = @Username"; 
                               // AND Password = @Password
                               // AND ResignDate IS NULL";
            

                SqlCommand cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@Username", request.Username);
                // cmd.Parameters.AddWithValue("@Password", request.Password);

                SqlDataReader reader = cmd.ExecuteReader();

                if (reader.Read())
                {
                    return Ok(new
                    {
                        IdNum = reader["IdNum"],
                        Username = reader["Username"],
                        FullName = reader["FirstName"].ToString() + " " + reader["LastName"].ToString()
                    });
                }
                else
                {
                    return Unauthorized("Invalid username or password or resigned employee");
                }
            }
        }
    }

    public class LoginRequest
    {
        public string Username { get; set; }
        public string Password { get; set; }
    }
}