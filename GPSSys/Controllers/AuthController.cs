using Microsoft.AspNetCore.Mvc;
using System.Data.SqlClient;
using Microsoft.Data.SqlClient;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IConfiguration _config;

    public AuthController(IConfiguration config)
    {
        _config = config;
    }

    [HttpPost("login")]
    public IActionResult Login([FromBody] LoginModel login)
    {
        string connStr = _config.GetConnectionString("DefaultConnection");

        using (SqlConnection con = new SqlConnection(connStr))
        {
            con.Open();

            string sql = @"SELECT EmployeeID, CompanyID
                           FROM UserAccount
                           WHERE Username = @Username
                           AND Password = @Password
                           AND IsActive = 1";

            SqlCommand cmd = new SqlCommand(sql, con);
            cmd.Parameters.AddWithValue("@Username", login.Username);
            cmd.Parameters.AddWithValue("@Password", login.Password);

            SqlDataReader rdr = cmd.ExecuteReader();

            if (rdr.Read())
            {
                return Ok(new
                {
                    success = true,
                    employeeID = rdr["EmployeeID"],
                    companyID = rdr["CompanyID"]
                });
            }
        }

        return Ok(new { success = false });
    }
}

public class LoginModel
{
    public string Username { get; set; }
    public string Password { get; set; }
}