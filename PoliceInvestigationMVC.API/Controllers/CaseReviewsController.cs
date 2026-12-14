using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoliceInvestigationMVC.API.DTOs;
using PoliceInvestigationMVC.Data;
using PoliceInvestigationMVC.Models;

namespace PoliceInvestigationMVC.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class CaseReviewsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public CaseReviewsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/CaseReviews
        [HttpGet]
        public async Task<ActionResult<IEnumerable<CaseReviewDto>>> GetCaseReviews()
        {
            var reviews = await _context.CaseReviews
                .AsNoTracking()
                .Include(r => r.Investigation)
                .OrderByDescending(r => r.ReviewDate)
                .Select(r => new CaseReviewDto
                {
                    Id = r.Id,
                    InvestigationId = r.InvestigationId,
                    CaseNumber = r.Investigation != null
                        ? r.Investigation.CaseNumber
                        : string.Empty,
                    ReviewComments = r.ReviewComments,
                    ReviewDate = r.ReviewDate,
                    ReviewStatus = r.ReviewStatus
                })
                .ToListAsync();

            return Ok(reviews);
        }

        // GET: api/CaseReviews/5
        [HttpGet("{id:int}")]
        public async Task<ActionResult<CaseReviewDto>> GetCaseReview(int id)
        {
            var review = await _context.CaseReviews
                .AsNoTracking()
                .Where(r => r.Id == id)
                .Select(r => new CaseReviewDto
                {
                    Id = r.Id,
                    InvestigationId = r.InvestigationId,
                    CaseNumber = r.Investigation != null
                        ? r.Investigation.CaseNumber
                        : string.Empty,
                    ReviewComments = r.ReviewComments,
                    ReviewDate = r.ReviewDate,
                    ReviewStatus = r.ReviewStatus
                })
                .FirstOrDefaultAsync();

            if (review == null)
            {
                return NotFound(new
                {
                    message = "Case review not found."
                });
            }

            return Ok(review);
        }

        // POST: api/CaseReviews
        [HttpPost]
        [Authorize(Roles = "Administrator")]
        public async Task<ActionResult<CaseReviewDto>> CreateCaseReview(
            CreateCaseReviewDto dto)
        {
            var investigationExists = await _context.Investigations
                .AnyAsync(i => i.Id == dto.InvestigationId);

            if (!investigationExists)
            {
                return BadRequest(new
                {
                    message = "Please select a valid investigation."
                });
            }

            var reviewExists = await _context.CaseReviews
                .AnyAsync(r => r.InvestigationId == dto.InvestigationId);

            if (reviewExists)
            {
                return Conflict(new
                {
                    message = "This investigation already has a review."
                });
            }

            var review = new CaseReview
            {
                InvestigationId = dto.InvestigationId,
                ReviewComments = dto.ReviewComments,
                ReviewStatus = dto.ReviewStatus,
                ReviewDate = DateTime.Now
            };

            _context.CaseReviews.Add(review);
            await _context.SaveChangesAsync();

            var result = await _context.CaseReviews
                .AsNoTracking()
                .Where(r => r.Id == review.Id)
                .Select(r => new CaseReviewDto
                {
                    Id = r.Id,
                    InvestigationId = r.InvestigationId,
                    CaseNumber = r.Investigation!.CaseNumber,
                    ReviewComments = r.ReviewComments,
                    ReviewDate = r.ReviewDate,
                    ReviewStatus = r.ReviewStatus
                })
                .FirstAsync();

            return CreatedAtAction(
                nameof(GetCaseReview),
                new { id = review.Id },
                result);
        }

        // PUT: api/CaseReviews/5
        [HttpPut("{id:int}")]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> UpdateCaseReview(
            int id,
            UpdateCaseReviewDto dto)
        {
            var review = await _context.CaseReviews
                .FirstOrDefaultAsync(r => r.Id == id);

            if (review == null)
            {
                return NotFound(new
                {
                    message = "Case review not found."
                });
            }

            review.ReviewComments = dto.ReviewComments;
            review.ReviewStatus = dto.ReviewStatus;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // DELETE: api/CaseReviews/5
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> DeleteCaseReview(int id)
        {
            var review = await _context.CaseReviews
                .FirstOrDefaultAsync(r => r.Id == id);

            if (review == null)
            {
                return NotFound(new
                {
                    message = "Case review not found."
                });
            }

            _context.CaseReviews.Remove(review);

            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}