using Connexta.Data.Helpers;
using Connexta.Data.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Connexta.Data.Services
{
    public class HashtagsService : IHashtagsService
    {
        private readonly AppDbContext _context;
        public HashtagsService(AppDbContext context)
        {
            _context = context;
        }

        public async Task ProcessHashtagsForNewPostAsync(string content)
        {

            var postHashtags = HashtagHelper.GetHashtags(content);
            foreach (var hashTag in postHashtags)
            {
                var hashTagDb = await _context.Hashtags.FirstOrDefaultAsync(n => n.Name == hashTag);
                if (hashTagDb != null)
                {
                    hashTagDb.Count += 1;
                    hashTagDb.DateUpdated = DateTime.UtcNow;
                    _context.Hashtags.Update(hashTagDb);
                    await _context.SaveChangesAsync();
                }
                else
                {
                    var newHashtag = new Hashtag()
                    {
                        Name = hashTag,
                        Count = 1,
                        DateCreated = DateTime.UtcNow,
                        DateUpdated = DateTime.UtcNow
                    };
                    await _context.Hashtags.AddAsync(newHashtag);
                    await _context.SaveChangesAsync();
                }
            }
        }

        public async Task ProcessHashtagsForRemovedPostAsync(string content)
        {

            var postHashtags = HashtagHelper.GetHashtags(content);
            foreach (var hashTag in postHashtags)
            {
                var hashTagDb = await _context.Hashtags.FirstOrDefaultAsync(n => n.Name == hashTag);
                if (hashTagDb != null)
                {
                    hashTagDb.Count -= 1;
                    hashTagDb.DateUpdated = DateTime.UtcNow;
                    _context.Hashtags.Update(hashTagDb);
                    await _context.SaveChangesAsync();
                }
            }
        }
    }
}
