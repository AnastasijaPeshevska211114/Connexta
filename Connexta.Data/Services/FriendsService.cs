using Connexta.Data;
using Connexta.Data.Dtos;
using Connexta.Data.Helpers.Constants;
using Connexta.Data.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Connexta.Data.Services
{
    public class FriendsService : IFriendsService
    {
        private readonly AppDbContext _context;
        private readonly INotificationsService _notificationsService;

        public FriendsService(AppDbContext context, INotificationsService notificationsService)
        {
            _context = context;
            _notificationsService = notificationsService;
        }

        public async Task<List<UserWithFriendsCountDto>> GetSuggestedFriendsAsync(int userId)
        {
            var existingFriendIds = await _context.Friendships
                .Where(f => f.SenderId == userId || f.ReceiverId == userId)
                .Select(f => f.SenderId == userId ? f.ReceiverId : f.SenderId)
                .ToListAsync();

            var pendingRequestIds = await _context.FriendRequests
                .Where(fr => (fr.SenderId == userId || fr.ReceiverId == userId) &&
                             fr.Status == FriendshipStatus.Pending)
                .Select(fr => fr.SenderId == userId ? fr.ReceiverId : fr.SenderId)
                .ToListAsync();

            var suggested = await _context.Users
                .AsNoTracking()
                .Where(u => u.Id != userId
                            && !existingFriendIds.Contains(u.Id)
                            && !pendingRequestIds.Contains(u.Id))
                .OrderByDescending(u => u.Id)
                .Take(5)
                .Select(u => new UserWithFriendsCountDto
                {
                    User = u,
                    FriendsCount = _context.Friendships.Count(f => f.SenderId == u.Id || f.ReceiverId == u.Id)
                })
                .ToListAsync();

            return suggested;
        }

      
        public async Task<FriendRequest> UpdateRequestAsync(int requestId, string newStatus)
        {
            var requestDb = await _context.FriendRequests
                .FirstOrDefaultAsync(n => n.Id == requestId);

            if (requestDb == null)
                return null;

            requestDb.Status = newStatus;
            requestDb.DateUpdated = DateTime.UtcNow;

         
            if (newStatus == FriendshipStatus.Accepted)
            {
                var friendship = new Friendship
                {
                    SenderId = requestDb.SenderId,
                    ReceiverId = requestDb.ReceiverId,
                    DateCreated = DateTime.UtcNow
                };

                await _context.Friendships.AddAsync(friendship);
            }

            _context.FriendRequests.Update(requestDb);
            await _context.SaveChangesAsync();

            if (newStatus == FriendshipStatus.Accepted)
            {
                var receiver = await _context.Users
                    .FirstOrDefaultAsync(u => u.Id == requestDb.ReceiverId);

                if (receiver != null)
                {
                    await _notificationsService.AddNewNotificationAsync(
                        userId: requestDb.SenderId,                         
                        notificationType: NotificationType.FriendRequestApproved,
                        userFullName: receiver.FullName,                    
                        postId: null
                    );
                }
            }

            return requestDb;
        }

        public async Task SendRequestAsync(int senderId, int receiverId)
        {
            var request = new FriendRequest
            {
                SenderId = senderId,
                ReceiverId = receiverId,
                Status = FriendshipStatus.Pending,
                DateCreated = DateTime.UtcNow,
                DateUpdated = DateTime.UtcNow
            };

            _context.FriendRequests.Add(request);
            await _context.SaveChangesAsync();

            var sender = await _context.Users.FirstOrDefaultAsync(u => u.Id == senderId);
            if (sender != null)
            {
                await _notificationsService.AddNewNotificationAsync(
                    userId: receiverId,                                   
                    notificationType: NotificationType.FriendRequest,
                    userFullName: sender.FullName,                 
                    postId: null
                );
            }
        }

        public async Task RemoveFriendAsync(int friendshipId)
        {
            var friendship = await _context.Friendships
                .FirstOrDefaultAsync(n => n.Id == friendshipId);

            if (friendship != null)
            {
                _context.Friendships.Remove(friendship);
                await _context.SaveChangesAsync();

                var requests = await _context.FriendRequests
                    .Where(n =>
                        (n.SenderId == friendship.SenderId && n.ReceiverId == friendship.ReceiverId) ||
                        (n.SenderId == friendship.ReceiverId && n.ReceiverId == friendship.SenderId))
                    .ToListAsync();

                if (requests.Any())
                {
                    _context.FriendRequests.RemoveRange(requests);
                    await _context.SaveChangesAsync();
                }
            }
        }

        public async Task<List<FriendRequest>> GetSentFriendRequestAsync(int userId)
        {
            return await _context.FriendRequests
                .Include(n => n.Sender)
                .Include(n => n.Receiver)
                .Where(f => f.SenderId == userId && f.Status == FriendshipStatus.Pending)
                .ToListAsync();
        }

        public async Task<List<FriendRequest>> GetReceivedFriendRequestAsync(int userId)
        {
            return await _context.FriendRequests
                .Include(n => n.Sender)
                .Include(n => n.Receiver)
                .Where(f => f.ReceiverId == userId && f.Status == FriendshipStatus.Pending)
                .ToListAsync();
        }

        public async Task<List<Friendship>> GetFriendsAsync(int userId)
        {
            return await _context.Friendships
                .Include(n => n.Sender)
                .Include(n => n.Receiver)
                .Where(n => n.SenderId == userId || n.ReceiverId == userId)
                .ToListAsync();
        }
    }
}
