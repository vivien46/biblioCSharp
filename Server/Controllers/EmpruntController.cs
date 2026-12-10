using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;
using System.Security.Claims;
using Server.Models;
using Server.Database;

namespace Server.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class EmpruntController : ControllerBase
    {
        private readonly DataContext _context;
        private readonly IWebHostEnvironment _hostingEnvironment;

        public EmpruntController(DataContext context, IWebHostEnvironment hostEnvironment)
        {
            _context = context;
            _hostingEnvironment = hostEnvironment;

        }

        // Identité lue dans le cookie de connexion (jamais dans un formulaire)
        private bool IsAdmin() => User.IsInRole("Admin");

        private int? CurrentUserId() =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

        // Renvoie l'emprunt sans le hash du mot de passe de l'utilisateur
        private static object ToDto(Emprunt emprunt) => new
        {
            emprunt.Id,
            emprunt.DateEmprunt,
            emprunt.DateRetour,
            emprunt.LivreId,
            emprunt.UserId,
            livre = emprunt.Livre == null ? null : new
            {
                emprunt.Livre.Id,
                emprunt.Livre.Titre,
                emprunt.Livre.Auteur,
                emprunt.Livre.Editeur,
                emprunt.Livre.Annee,
                emprunt.Livre.ISBN,
                emprunt.Livre.ImageUrl,
            },
            user = emprunt.User == null ? null : new
            {
                emprunt.User.Id,
                emprunt.User.Username,
                emprunt.User.Email,
                emprunt.User.Role,
            },
        };

        [HttpGet]
        public async Task<IActionResult> GetEmprunts()
        {
            var query = _context.Emprunts
                .Include(e => e.User)
                .Include(e => e.Livre)
                .AsQueryable();

            // Un admin voit tous les emprunts, un utilisateur normal seulement les siens
            if (!IsAdmin())
            {
                var userId = CurrentUserId();
                if (userId == null)
                {
                    return Unauthorized();
                }
                query = query.Where(e => e.UserId == userId.Value);
            }

            var emprunts = await query.ToListAsync();
            return Ok(emprunts.Select(ToDto));

        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetEmprunt(int id)
        {
            var emprunt = await _context.Emprunts
                .Include(e => e.User)
                .Include(e => e.Livre)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (emprunt == null)
            {
                return NotFound("Emprunt non trouvé");
            }

            // Un utilisateur normal ne peut pas voir l'emprunt d'un autre (404, pas 403)
            if (!IsAdmin() && emprunt.UserId != CurrentUserId())
            {
                return NotFound("Emprunt non trouvé");
            }

            return Ok(ToDto(emprunt));
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("add")]
        public async Task<IActionResult> AddEmprunt([FromForm] string dateEmprunt, [FromForm] string dateRetour, [FromForm] int livreId, [FromForm] int userId)
        {
            try
            {
        // Conversion des dates du format jj/mm/aaaa en DateTime
        DateTime dateEmpruntConverted = DateTime.ParseExact(dateEmprunt, "dd/MM/yyyy", CultureInfo.InvariantCulture);

        DateTime dateRetourConverted;
        if (!string.IsNullOrEmpty(dateRetour))
        {
            dateRetourConverted = DateTime.ParseExact(dateRetour, "dd/MM/yyyy", CultureInfo.InvariantCulture);
        }
        else
        {
            // Si la date de retour n'est pas spécifiée, ajouter 14 jours à la date d'emprunt
            dateRetourConverted = dateEmpruntConverted.AddDays(14);
        }

        // Forcer les dates en UTC
        dateEmpruntConverted = DateTime.SpecifyKind(dateEmpruntConverted, DateTimeKind.Utc);
        dateRetourConverted = DateTime.SpecifyKind(dateRetourConverted, DateTimeKind.Utc);

        // Création de l'emprunt
        Emprunt emprunt = new Emprunt
        {
            DateEmprunt = dateEmpruntConverted,
            DateRetour = dateRetourConverted,
            LivreId = livreId,
            UserId = userId
        };

        // Sauvegarde dans la base de données
        _context.Emprunts.Add(emprunt);
        await _context.SaveChangesAsync();

        var empruntCreated = await _context.Emprunts
            .Include(e => e.User)
            .Include(e => e.Livre)
            .FirstOrDefaultAsync(e => e.Id == emprunt.Id);

        // Retourner une réponse avec l'emprunt créé
        return CreatedAtAction("GetEmprunt", new { id = emprunt.Id }, ToDto(empruntCreated ?? emprunt));
    }
    catch (Exception ex)
    {
        return BadRequest(new { error = ex.Message });
    }
}


        [Authorize(Roles = "Admin")]
        [HttpPut("edit/{id}")]
        public async Task<ActionResult> UpdateEmprunt(int id, [FromForm] Emprunt emprunt)
        {
            if (id != emprunt.Id)
            {
                return BadRequest("ID de l'emprunt ne correspond pas.");
            }

            var existingEmprunt = await _context.Emprunts.FindAsync(id);
            if (existingEmprunt == null)
            {
                return NotFound("Emprunt non trouvé.");
            }

            existingEmprunt.LivreId = emprunt.LivreId;
            existingEmprunt.UserId = emprunt.UserId;
            existingEmprunt.DateEmprunt = emprunt.DateEmprunt;
            existingEmprunt.DateRetour = emprunt.DateRetour;

            _context.Entry(existingEmprunt).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!EmpruntExists(id))
                {
                    return NotFound("Emprunt non trouvé.");
                }
                else
                {
                    throw;
                }
            }

            return NoContent();
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<ActionResult> DeleteEmprunt(int id)
        {
            var emprunt = await _context.Emprunts.FindAsync(id);
            if (emprunt == null)
            {
                return NotFound("Emprunt non trouvé.");
            }

            _context.Emprunts.Remove(emprunt);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool EmpruntExists(int id)
        {
            return _context.Emprunts.Any(e => e.Id == id);
        }

    }
}