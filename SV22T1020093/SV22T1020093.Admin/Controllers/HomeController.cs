using Microsoft.AspNetCore.Mvc;
using SV22T1020093.Admin.Models;
using System.Diagnostics;

namespace SV22T1020093.Admin.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
