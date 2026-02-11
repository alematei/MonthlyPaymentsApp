using Microsoft.AspNetCore.Mvc;
using MonthlyFinance.Server.Services.ImportingExternalData;

namespace MonthlyFinance.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TradevilleController(ITradevilleWebSocketService tradeville, ILogger<TradevilleController> logger) : ControllerBase
{
    private readonly ITradevilleWebSocketService _tradeville = tradeville;
    private readonly ILogger<TradevilleController> _logger = logger;

    [HttpGet("status")]
    public IActionResult GetStatus()
    {
        return Ok(new { connected = _tradeville.IsConnected });
    }

    [HttpPost("connect")]
    public async Task<IActionResult> Connect()
    {
        try
        {
            await _tradeville.ConnectAsync();
            return Ok(new { success = true, message = "Connected to Tradeville" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to connect to Tradeville");
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    [HttpPost("disconnect")]
    public async Task<IActionResult> Disconnect()
    {
        try
        {
            await _tradeville.DisconnectAsync();
            return Ok(new { success = true, message = "Disconnected from Tradeville" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to disconnect from Tradeville");
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    [HttpPost("send")]
    public async Task<IActionResult> SendMessage([FromBody] TradevilleSendRequest request)
    {
        if (!_tradeville.IsConnected)
        {
            return BadRequest(new { success = false, message = "Not connected to Tradeville" });
        }

        try
        {
            await _tradeville.SendAsync(request.Message);
            return Ok(new { success = true, message = "Message sent" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send message to Tradeville");
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] TradevilleLoginRequest request)
    {
        if (!_tradeville.IsConnected)
        {
            return BadRequest(new { success = false, message = "Not connected to Tradeville" });
        }

        try
        {
            var loginMessage = System.Text.Json.JsonSerializer.Serialize(new
            {
                cmd = "login",
                prm = new
                {
                    coduser = request.Username,
                    parola = request.Password,
                    demo = request.Demo
                }
            });

            await _tradeville.SendAsync(loginMessage);
            return Ok(new { success = true, message = "Login command sent" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send login to Tradeville");
            return BadRequest(new { success = false, message = ex.Message });
        }
    }
}

public class TradevilleSendRequest
{
    public string Message { get; set; } = string.Empty;
}

public class TradevilleLoginRequest
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public bool Demo { get; set; } = true;
}
