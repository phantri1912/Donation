using Donation.Data;
using Donation.Data.Models;

namespace Donation.Services
{
    public class GuestBLL
    {
        private readonly GrabTuThienContext _context;
        public GuestBLL(GrabTuThienContext context)
        {
            _context = context;
        }
        public async Task<Guest?> GetGuestByIdAsync(int guestId)
        {
            return await _context.Guests.FindAsync(guestId);
        }
    }
}
