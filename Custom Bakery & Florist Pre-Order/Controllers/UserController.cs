using Custom_Bakery___Florist_Pre_Order.Data;
using Custom_Bakery___Florist_Pre_Order.Models;
using Custom_Bakery___Florist_Pre_Order.Modules;
using Custom_Bakery___Florist_Pre_Order.Services;
using Custom_Bakery___Florist_Pre_Order.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Org.BouncyCastle.Security.Certificates;
using System.Reflection.PortableExecutable;
using System.Runtime.ConstrainedExecution;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.VisualBasic;
using Microsoft.Identity.Client.Extensions.Msal;

namespace Custom_Bakery___Florist_Pre_Order.Controllers
{
    public enum AuthenticationStatus
    {
        NotAuthenticated,
        IdentifierNotSet,
        NotFound,
        Authenticated,
    }

    // note: [AllowAnonymous] allows non-authorized requests, so user can enter the page without being authorized which is checked via [Authorize]
    [Authorize(Roles = "Customer")]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("authentication")]
    //[ValidateAntiForgeryToken] // protects your POST action from CSRF attacks (usually automatically generated from HttpPost, annotating it here as an example)
    public class UserController : Controller
    {
        AppDbContext db;
        IWebHostEnvironment iwebhost;
        IEmailService email_service;
        ThumbnailService thumbnails;

        public UserController(AppDbContext db, IWebHostEnvironment iwebhost, IEmailService email_service, ThumbnailService thumbnails)
        {
            this.db = db;
            this.iwebhost = iwebhost;
            this.email_service = email_service;
            this.thumbnails = thumbnails;
        }

        private async Task<bool> SignInAsync(Customer user, bool persistent = true)
        {
            // already authorized, sign out first
            if (IsUserAuthenticated().Status == AuthenticationStatus.Authenticated) return false;

            try
            {
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Role, "Customer"),
                    new Claim(ClaimTypes.Name, user.CustomerName),
                    new Claim(
                        ClaimTypes.NameIdentifier,
                        user.CustomerID.ToString()
                    )
                };

                var identity = new ClaimsIdentity(
                    claims,
                    CookieAuthenticationDefaults.AuthenticationScheme
                );

                var principal = new ClaimsPrincipal(identity);

                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    principal,
                    new AuthenticationProperties
                    {
                        IsPersistent = persistent,
                        ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
                    }
                );

                return true;
            }
            catch
            {
                return false;
            }
        }

        private async Task<bool> SignOutAsync()
        {
            // not authorized, true
            if (IsUserAuthenticated().Status != AuthenticationStatus.Authenticated) return true;

            try
            {
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return true;
            } catch
            {
                return false;
            }
        }

        private (AuthenticationStatus Status, int? UserID) IsUserAuthenticated()
        {
            // HttpContext.User.Identity?.IsAuthenticated will return true if the cookie still exists. User.Identity may be null so we place a ?
            if (HttpContext.User.Identity?.IsAuthenticated != true) return (AuthenticationStatus.NotAuthenticated, null);

            // find value based on the key (also known as the ClaimType, e.g: HttpContext.User.FindFirstValue("myCustomClaim" OR CONSTANTS ClaimTypes.Name);
            string? id_string = HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(id_string, out int user_id)) return (AuthenticationStatus.IdentifierNotSet, null);
            
            return (AuthenticationStatus.Authenticated, user_id);
        }

        private async Task<(Customer? UserData, AuthenticationStatus Status)> GetUserDataAsync()
        {
            var result = IsUserAuthenticated();
            if (result.Status != AuthenticationStatus.Authenticated) return (null, result.Status);

            var user = await db.Customers.FindAsync(result.UserID);
            if (user is null) return (null, AuthenticationStatus.NotFound);

            return (user, AuthenticationStatus.Authenticated);
        }

        private void ClearPendingRegistration()
        {
            HttpContext.Session.Remove("pending_registration");
        }
        private string? GetPendingRegistrationJson() => HttpContext.Session.GetString("pending_registration");
        private void CachePendingRegistration(PendingRegistrationViewModel model) => HttpContext.Session.SetString("pending_registration", JsonSerializer.Serialize<PendingRegistrationViewModel>(model));
        private PendingRegistrationViewModel? DeserializePendingRegistration()
        {
            string? json = HttpContext.Session.GetString("pending_registration");
            if (json is null) return null;
            return JsonSerializer.Deserialize<PendingRegistrationViewModel>(json);
        }

        [AllowAnonymous]
        public IActionResult Register()
        {
            // makes sure use is not already logged in
            if (IsUserAuthenticated().Status == AuthenticationStatus.Authenticated)
            {
                TempData["Error"] = "Please log out before creating another account.";
                return RedirectToAction(nameof(Home));
            }

            // clear session to re-enter credentials
            ClearPendingRegistration();

            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Register(CustomerRegistrationViewModel user_view_model)
        {
            if (IsUserAuthenticated().Status == AuthenticationStatus.Authenticated)
            {
                TempData["Error"] = "Please log out before creating another account.";
                return RedirectToAction(nameof(Home));
            }

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Something went wrong. Please try again.";
                return View(user_view_model); // return user_view_model to maintain user inputs
            }

            // makes sure username is not already taken
            if (db.Customers.Any(c => c.CustomerName == user_view_model.CustomerName))
            {
                ModelState.AddModelError(
                    nameof(user_view_model.CustomerName),
                    "Username already taken."
                );
                return View(user_view_model);
            }

            // makes sure email is not already registered
            if (db.Customers.Any(c => c.Email == user_view_model.Email))
            {
                ModelState.AddModelError(
                    nameof(user_view_model.Email),
                    "Email already registered."
                );
                return View(user_view_model);
            }

            // create registration
            var hasher = new PasswordHasher<PendingRegistrationViewModel>();
            var registration = new PendingRegistrationViewModel
            {
                Name = user_view_model.CustomerName,
                Email = user_view_model.Email,
            };
            registration.PasswordHash = hasher.HashPassword(registration, user_view_model.Password);

            // serialize data
            CachePendingRegistration(registration);

            //db.PendingRegistrations.Add(registration);
            //bool success = await db.HandleSaveChangesAsync();
            //if (!success)
            //{
            //    // failed to save
            //    db.Entry(registration).State = EntityState.Detached; // marks this data to not be tracked in the context, so the next SaveChanges() will not save this data
            //    TempData["Error"] = "Something went wrong. Please try again.";
            //    return View();
            //}

            return RedirectToAction(nameof(Validation));
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Validation()
        {
            var pendingRegistration = DeserializePendingRegistration();
            if (pendingRegistration is null)
            {
                TempData["Error"] = "Invalid session.";
                return RedirectToAction(nameof(Register));
            }

            var model = new ValidationViewModel
            {
                Email = pendingRegistration.Email,
                Sending = pendingRegistration.Sending,
                ShouldSendCode =
                    !pendingRegistration.Sending &&
                    (pendingRegistration.VerificationCode is null ||
                    pendingRegistration.VerificationCodeExpiry <= DateTime.UtcNow)
            };

            pendingRegistration.Sending = true;
            CachePendingRegistration(pendingRegistration);

            return View(model);
        }

        // this HttpPost is fired via fetch in Validation.cshtml, which is why returning a View or RedirectToAction here does nothing, because the behaviour is customized/handled in JS
        // returning a value here, returns a response to the fetch() called in Validation.cshtml, similar to RemoteFunction in ROBLOX STUDIO
        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> RequestValidation(CancellationToken cancellationToken)
        {
            var pendingRegistration = DeserializePendingRegistration();
            if (pendingRegistration is null)
            {
                return Unauthorized(new
                {
                    message = "Your registration session has expired."
                });
            }

            if (pendingRegistration.SendTimeoutUntil > DateTime.UtcNow)
            {
                return StatusCode(StatusCodes.Status429TooManyRequests, new
                {
                    message = "Please wait before requesting another code."
                });
            }

            if (pendingRegistration.SendCount >= 3)
            {
                pendingRegistration.SendCount = 0;
                pendingRegistration.SendTimeoutUntil = DateTime.UtcNow.AddSeconds(60);
                CachePendingRegistration(pendingRegistration);
                return StatusCode(StatusCodes.Status429TooManyRequests, new
                {
                    message = "Too many verification-code requests."
                });
            }

            pendingRegistration.VerificationCode = System.Security.Cryptography.RandomNumberGenerator
                .GetInt32(0, 100_000)
                .ToString("D5");
            pendingRegistration.VerificationCodeExpiry = DateTime.UtcNow.AddMinutes(5);

            pendingRegistration.SendCount++;
            pendingRegistration.SendTimeoutUntil = DateTime.UtcNow.AddSeconds(10); // set this first to prevent dumbasses trying to crack the code or sum shit
            CachePendingRegistration(pendingRegistration);

            try
            {
                Console.WriteLine("awaiting response:");
                await email_service.SendEmailAsync(
                    pendingRegistration.Email,
                    "Verification",
                    $"""
                    Your verification code is: {pendingRegistration.VerificationCode}
                    
                    This code expires in 5 minutes.
                    If you did not request this code, you can ignore this email.
                    """
                    );

                pendingRegistration.Sending = false;
                pendingRegistration.SendTimeoutUntil = DateTime.UtcNow.AddSeconds(5); // reset to 5 seconds
                CachePendingRegistration(pendingRegistration);

                Console.WriteLine("got");
                return Ok(new
                {
                    message = $"OTP sent to {pendingRegistration.Email}!",
                    expiry = pendingRegistration.VerificationCodeExpiry
                });
            }
            catch (Exception err)
            {
                // Permit another attempt because this email was not sent.
                pendingRegistration.VerificationCode = null;
                pendingRegistration.VerificationCodeExpiry = null;
                pendingRegistration.SendCount--;

                CachePendingRegistration(pendingRegistration);

                return StatusCode(StatusCodes.Status500InternalServerError, new
                {
                    message = $"Failed to send the verification email. Please try again. {err}"
                });
            }
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> VerifyCode(string? code)
        {
            var pendingRegistration = DeserializePendingRegistration();
            if (pendingRegistration is null)
            {
                TempData["Error"] = "Your registration session has expired.";
                return RedirectToAction(nameof(Register));
            }

            IActionResult ShowError(string message)
            {
                return View("Validation", new ValidationViewModel
                {
                    Email = pendingRegistration.Email,
                    ShouldSendCode = false,
                    ErrorMessage = message
                });
            }

            if (pendingRegistration.IncorrectCodeAttempts >= 5)
            {
                ClearPendingRegistration();
                Console.WriteLine("Too many incorrect attempts. Please restart registration.");
                TempData["Error"] = "Too many incorrect attempts. Please restart registration.";
                return RedirectToAction(nameof(Register));
            }

            if (pendingRegistration.VerificationCode is null ||
                pendingRegistration.VerificationCodeExpiry is null ||
                pendingRegistration.VerificationCodeExpiry <= DateTime.UtcNow)
            {
                return ShowError("Your verification code has expired. Please request a new code.");
            }

            if (code is null ||
                !System.Text.RegularExpressions.Regex.IsMatch(code, @"\A[0-9]{5}\z"))
            {
                return ShowError("Please enter a five-digit code.");
            }

            if (code != pendingRegistration.VerificationCode)
            {
                pendingRegistration.IncorrectCodeAttempts++;
                if (pendingRegistration.IncorrectCodeAttempts >= 5) pendingRegistration.VerificationCode = null;
                CachePendingRegistration(pendingRegistration);

                int remaining = 5 - pendingRegistration.IncorrectCodeAttempts;
                return ShowError(remaining > 0
                    ? $"Incorrect code. You have {remaining} attempts remaining."
                    : "Too many incorrect attempts. Please restart registration.");
            }

            // validated
           
            // create account
            var user = new Customer
            {
                CustomerName = pendingRegistration.Name,
                Email = pendingRegistration.Email,
                PasswordHash = pendingRegistration.PasswordHash,
                Status = Enums.UserStatus.Active,
            };

            db.Customers.Add(user);
            bool success = await db.HandleSaveChangesAsync();
            if (!success) return ShowError("Failed to create account. Please try again.");

            // clear this since the account is already in database
            ClearPendingRegistration();

            // set-up cookie for login token
            bool signIn_success = await SignInAsync(user);
            if (!signIn_success)
            {
                TempData["Error"] = "Your account was created, but automatic sign-in failed. Please log in.";
                return RedirectToAction(nameof(Login));
            }
            

            // Replace this with your actual post-registration destination.
            return RedirectToAction(nameof(Home));
        }

        [AllowAnonymous]
        public async Task<IActionResult> Login()
        {
            if (IsUserAuthenticated().Status == AuthenticationStatus.Authenticated)
            {
                TempData["Error"] = "You must log out first.";
                return RedirectToAction(nameof(Home));
            }

            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> Login(CustomerLoginViewModel model, bool keepLogged)
        {
            if (IsUserAuthenticated().Status == AuthenticationStatus.Authenticated)
            {
                TempData["Error"] = "You must log out first.";
                return RedirectToAction(nameof(Home));
            }

            if (!ModelState.IsValid) return View();

            // find user
            var user_data = await db.Customers.FirstOrDefaultAsync(v => v.CustomerName == model.User || v.Email == model.User);
            if (user_data is null)
            {
                ModelState.AddModelError(nameof(model.User), "User not found.");
                return View();
            }

            // before loggin in, check for user status

            if (user_data.Status == Enums.UserStatus.Inactive)
            {
                TempData["Error"] = "User account is deactivated, please contact an admin to re-activate your account.";
                return View();
            }

            if (user_data.Status == Enums.UserStatus.Suspended && user_data.SuspensionPeriod is DateTime suspended_until)
            {
                if (suspended_until > DateTime.UtcNow)
                {
                    // still suspended
                    TempData["Error"] = $"Account suspended until {suspended_until}.";
                    return View();
                }

                // not suspended anymore
                user_data.SuspensionPeriod = null;
                user_data.LoginAttempts = 0;
            }
            else if (user_data.Status == Enums.UserStatus.Suspended)
            {
                TempData["Error"] = "Your account is suspended. Please contact the shop manager.";
                return View();
            }

            user_data.Status = Enums.UserStatus.Active;

            // makes sure password match
            var hasher = new PasswordHasher<Customer>();
            var result = hasher.VerifyHashedPassword(user_data, user_data.PasswordHash, model.Password);

            if (result == PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError(nameof(model.Password), "Password does not match.");

                if (user_data.LoginAttempts >= 5)
                {
                    user_data.Status = Enums.UserStatus.Suspended;
                    user_data.SuspensionPeriod = DateTime.UtcNow.AddMinutes(5);
                    user_data.LoginAttempts = 0;

                    TempData["Error"] = "Too many attempts, your account has been suspended.";
                    await db.SaveChangesAsync();
                    return View();
                }

                user_data.LoginAttempts++;
                await db.SaveChangesAsync();
                return View();
            }

            // rehash password
            if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                user_data.PasswordHash = hasher.HashPassword(user_data, model.Password);
                bool success = await db.HandleSaveChangesAsync();
                if (!success)
                {
                    TempData["Error"] = "Something went wrong. Please try again.";
                    return View();
                }
            }

            Console.WriteLine($"log: {keepLogged}");

            // sign in
            user_data.LoginAttempts = 0;
            await db.SaveChangesAsync();
            bool signin_success = await SignInAsync(user_data, keepLogged);
            if (!signin_success)
            {
                TempData["Error"] = "Something went wronbg. Please try again.";
                return View();
            }

            return RedirectToAction(nameof(Home));
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await SignOutAsync();
            return RedirectToAction(nameof(Login));
        }

        public async Task<IActionResult> Home()
        {
            // not implicitly checking if it is authorized here or not because the data annotation [Authorize] already does that
            var user_data = (await GetUserDataAsync()).UserData;

            return user_data == null ? NotFound() : View(user_data);
        }
        [HttpPost, RequestSizeLimit(3 * 1024 * 1024)]
        public async Task<IActionResult> UpdateThumbnail(IFormFile? thumbnail, bool removeThumbnail)
        {
            var customer = (await GetUserDataAsync()).UserData;
            if (customer == null) return NotFound();
            var previous = customer.Thumbnail;
            string? uploaded = null;
            try
            {
                if (!removeThumbnail)
                {
                    if (thumbnail == null) throw new InvalidOperationException("Choose a profile picture first.");
                    uploaded = await thumbnails.SaveAsync(thumbnail, HttpContext.RequestAborted);
                }
                customer.Thumbnail = uploaded;
                await db.SaveChangesAsync();
            }
            catch (InvalidOperationException error)
            {
                customer.Thumbnail = previous;
                thumbnails.Delete(uploaded);
                ModelState.AddModelError("", error.Message);
                return View("Home", customer);
            }
            catch
            {
                customer.Thumbnail = previous;
                thumbnails.Delete(uploaded);
                throw;
            }
            thumbnails.Delete(previous);
            TempData["Success"] = removeThumbnail ? "Profile picture removed." : "Profile picture updated.";
            return RedirectToAction(nameof(Home));
        }
    }
}
