using Microsoft.AspNetCore.Mvc;
using System.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Data.SqlClient;

[ApiController]
[Route("api/testdb")]
public class TestDbController : ControllerBase
{
    private readonly IConfiguration _config;

    public TestDbController(IConfiguration config)
    {
        _config = config;
    }

    [HttpGet]
    public IActionResult TestConnection()
    {
        string connStr = _config.GetConnectionString("DefaultConnection");

        using (SqlConnection conn = new SqlConnection(connStr))
        {
            conn.Open();
            return Ok("Database connected successfully!");
        }
    }
}