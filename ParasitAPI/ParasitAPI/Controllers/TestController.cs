using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ParasitAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TestController : ControllerBase
    {
        // ✅ Accessible to any authenticated user with role "User"
        [HttpGet("user")]
        [Authorize(Roles = "User")]
        public IActionResult UserTest()
        {
            return Ok(new
            {
                Message = "Hello, User! You have access to the user endpoint.",
                UserName = User.Identity?.Name
            });
        }

        // ✅ Accessible only to authenticated users with role "Admin"
        [HttpGet("admin")]
        [Authorize(Roles = "Admin")]
        public IActionResult AdminTest()
        {
            return Ok(new
            {
                Message = "Hello, Admin! You have access to the admin endpoint.",
                UserName = User.Identity?.Name
            });
        }
    }
}
