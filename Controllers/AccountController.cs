using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using RestaurantManagement.Models;
using RestaurantManagement.Interfaces;

namespace RestaurantManagement.Controllers;

/// <summary>
/// Quản lý xác thực người dùng: đăng nhập, đăng ký tài khoản khách hàng và đăng xuất.
/// </summary>
public class AccountController : Controller
{
    private readonly IUserRepository _userRepo;
    private readonly IPasswordHasher<AppUser> _hasher;

    public AccountController(IUserRepository userRepo, IPasswordHasher<AppUser> hasher)
    {
        _userRepo = userRepo;
        _hasher = hasher;
    }

    /// <summary>Tạo Cookie xác thực chứa mã định danh, họ tên và vai trò người dùng.</summary>
    private Task SignInUserAsync(AppUser user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Role, user.Role)
        };
        return HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));
    }

    /// <summary>Hiển thị trang đăng nhập.</summary>
    [HttpGet]
    public IActionResult Login(string? returnUrl)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    /// <summary>Xác thực thông tin đăng nhập và điều hướng về trang tương ứng theo vai trò.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string username, string password, string? returnUrl)
    {
        username = username?.Trim() ?? "";
        password = password?.Trim() ?? "";
        var user = await _userRepo.GetByUsernameAsync(username);
        if (user == null || _hasher.VerifyHashedPassword(user, user.PasswordHash, password) == PasswordVerificationResult.Failed)
        {
            ViewBag.Error = "Sai tên đăng nhập hoặc mật khẩu.";
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        await SignInUserAsync(user);

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return user.Role switch
        {
            Roles.Staff => RedirectToAction("Index", "Waiter"),
            Roles.Kitchen => RedirectToAction("Index", "Kitchen"),
            Roles.Customer => RedirectToAction("Index", "Reservation"),
            _ => RedirectToAction("Index", "Admin")
        };
    }

    /// <summary>Hiển thị trang đăng ký tài khoản khách hàng.</summary>
    [HttpGet]
    public IActionResult Register() => View();

    /// <summary>Đăng ký tài khoản khách hàng mới, băm mật khẩu và tự động đăng nhập.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(string username, string fullName, string email, string phone, string password, string confirmPassword)
    {
        if (password != confirmPassword)
        {
            ViewBag.Error = "Mật khẩu xác nhận không khớp.";
            return View();
        }

        if (await _userRepo.ExistsByUsernameAsync(username))
        {
            ViewBag.Error = "Tên đăng nhập đã tồn tại.";
            return View();
        }

        var user = new AppUser
        {
            Username = username.Trim(),
            FullName = fullName.Trim(),
            Email = email?.Trim(),
            Phone = phone?.Trim(),
            Role = Roles.Customer
        };

        user.PasswordHash = _hasher.HashPassword(user, password);
        await _userRepo.AddAsync(user);
        await SignInUserAsync(user);

        return RedirectToAction("Index", "Reservation");
    }

    /// <summary>Đăng xuất khỏi hệ thống và quay về trang chủ.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    /// <summary>Hiển thị trang thông báo không đủ quyền truy cập.</summary>
    public IActionResult Denied() => View();
}
