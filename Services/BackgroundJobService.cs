using HRMS.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace HRMS.Services
{
    public class BackgroundJobService
    {
        private readonly AppDbContext _context;

        public BackgroundJobService(AppDbContext context)
        {
            _context = context;
        }

        public async Task DeleteFakeAccountsJobAsync()
        {
            var fakeAccounts = await _context.UserAccounts
                .Include(ua => ua.User)
                .Where(ua => ua.Is_First_Login == true
                          && ua.Last_Login == null
                          && ua.Created_At < DateTime.UtcNow.AddDays(-1))
                .ToListAsync();

            if (fakeAccounts.Any())
            {
                foreach (var account in fakeAccounts)
                {
                    if (account.User != null)
                    {
                        _context.Users.Remove(account.User);
                    }
                    _context.UserAccounts.Remove(account);
                }

                await _context.SaveChangesAsync();
            }
        }
    }
}
