
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using webproglamlamaproje.Models;
using webproglamlamaproje.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Rendering;

[Authorize(Roles = "Admin")]
public class HizmetController : Controller
{
    private readonly ApplicationDbContext _context;

    public HizmetController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: HIZMETS
    public async Task<IActionResult> Index()    
    {
        var hizmetler = _context.Hizmetler.Include(h => h.Klinik);

        return View(await _context.Hizmetler.ToListAsync());
    }

    // GET: HIZMETS/Details/5
    public async Task<IActionResult> Details(int? hizmetid)
    {
        if (hizmetid == null)
        {
            return NotFound();
        }

        var hizmet = await _context.Hizmetler
            .FirstOrDefaultAsync(m => m.HizmetId == hizmetid);
        if (hizmet == null)
        {
            return NotFound();
        }

        return View(hizmet);
    }

    // GET: HIZMETS/Create
    public IActionResult Create()
    {
        ViewData["KlinikId"] = new SelectList(
        _context.Klinikler,
        "KlinikId",
        "KlinikAdi");

        return View();
    }

    // POST: HIZMETS/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("HizmetId,HizmetAdi,Aciklama,SureDakika,Ucret,AktifMi,KlinikId,Klinik")] Hizmet hizmet)
    {
        if (!await _context.Klinikler.AnyAsync(k => k.KlinikId == hizmet.KlinikId))
        {
            ModelState.AddModelError(
                nameof(Hizmet.KlinikId),
                "Geçerli bir klinik seçmelisiniz.");
        }

        if (ModelState.IsValid)
        {
            _context.Add(hizmet);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        ViewData["KlinikId"] = new SelectList(
        _context.Klinikler,
        "KlinikId",
        "KlinikAdi",
        hizmet.KlinikId);

        return View(hizmet);
    }

    // GET: HIZMETS/Edit/5
    public async Task<IActionResult> Edit(int? hizmetid)
    {
        if (hizmetid == null)
        {
            return NotFound();
        }

        var hizmet = await _context.Hizmetler.FindAsync(hizmetid);
        if (hizmet == null)
        {
            return NotFound();
        }
        return View(hizmet);
    }

    // POST: HIZMETS/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int? hizmetid, [Bind("HizmetId,HizmetAdi,Aciklama,SureDakika,Ucret,AktifMi,KlinikId,Klinik")] Hizmet hizmet)
    {
        if (hizmetid != hizmet.HizmetId)
        {
            return NotFound();
        }

        if (!await _context.Klinikler.AnyAsync( k => k.KlinikId == hizmet.KlinikId))
        {
            ModelState.AddModelError(
                nameof(Hizmet.KlinikId),
                "Geçerli bir klinik seçmelisiniz.");
        }

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(hizmet);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!HizmetExists(hizmet.HizmetId))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            return RedirectToAction(nameof(Index));
        }

        ViewData["KlinikId"] = new SelectList(
        _context.Klinikler,
        "KlinikId",
        "KlinikAdi",
        hizmet.KlinikId);

        return View(hizmet);
    }

    // GET: HIZMETS/Delete/5
    public async Task<IActionResult> Delete(int? hizmetid)
    {
        if (hizmetid == null)
        {
            return NotFound();
        }

        var hizmet = await _context.Hizmetler
            .FirstOrDefaultAsync(m => m.HizmetId == hizmetid);
        if (hizmet == null)
        {
            return NotFound();
        }

        return View(hizmet);
    }

    // POST: HIZMETS/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int? hizmetid)
    {
        var hizmet = await _context.Hizmetler.FindAsync(hizmetid);
        if (hizmet != null)
        {
            _context.Hizmetler.Remove(hizmet);
        }

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private bool HizmetExists(int? hizmetid)
    {
        return _context.Hizmetler.Any(e => e.HizmetId == hizmetid);
    }
}
