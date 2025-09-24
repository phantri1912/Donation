using Donation.Data;
using Donation.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Donation.Controllers
{
    public class UserController : Controller
    {
        public readonly GrabTuThienContext db;
        public UserController(GrabTuThienContext _context)
        {
            db = _context;
        }
        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }
        [HttpPost]
        public IActionResult Index(RegisterVM viewModel)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    var user = db.Users.Where(u => u.Email == viewModel.Email).FirstOrDefault();
                    if (user != null)
                    {
                        ModelState.AddModelError("", "Email đã tồn tại");
                        return View(viewModel);
                    }
                    var newUser = new Data.Models.User()
                    {
                        FullName = viewModel.FullName,
                        Email = viewModel.Email,
                        Address = viewModel.Address,
                        Phone = viewModel.Phone,
                        PasswordHash = BCrypt.Net.BCrypt.HashPassword(viewModel.Password),
                        CreateAt = DateTime.Now,
                        Role = "user",
                        Wallet = 0
                    };
                    db.Users.Add(newUser);
                    db.SaveChanges();
                    return RedirectToAction("Index", "Home");
                }
                else
                {
                    return View(viewModel);
                }
            }catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
            }
            return View();
        }
    }
}
