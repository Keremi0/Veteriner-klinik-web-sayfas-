
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using webproglamlamaproje.Models;
using webproglamlamaproje.Data;
using Microsoft.AspNetCore.Authorization;

[Authorize(Roles = "Admin")]
public class KlinikController : Controller
{

    private readonly ApplicationDbContext _context;

    public KlinikController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: KLINIKS
    public async Task<IActionResult> Index()    
    {
        return View(await _context.Klinikler.ToListAsync());
    }

    // GET: KLINIKS/Details/5
    public async Task<IActionResult> Details(int? klinikid)
    {
        if (klinikid == null)
        {
            return NotFound();
        }

        var klinik = await _context.Klinikler
            .FirstOrDefaultAsync(m => m.KlinikId == klinikid);
        if (klinik == null)
        {
            return NotFound();
        }

        return View(klinik);
    }

    // GET: KLINIKS/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: KLINIKS/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("KlinikId,KlinikAdi,Adres,Telefon,Email,AktifMi,Hizmetler,CalismaSaatleri")] Klinik klinik)
    {
        if (ModelState.IsValid)
        {
            _context.Add(klinik);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(klinik);
    }

    // GET: KLINIKS/Edit/5
    public async Task<IActionResult> Edit(int? klinikid)
    {
        if (klinikid == null)
        {
            return NotFound();
        }

        var klinik = await _context.Klinikler.FindAsync(klinikid);
        if (klinik == null)
        {
            return NotFound();
        }
        return View(klinik);
    }

    // POST: KLINIKS/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int? klinikid, [Bind("KlinikId,KlinikAdi,Adres,Telefon,Email,AktifMi,Hizmetler,CalismaSaatleri")] Klinik klinik)
    {
        if (klinikid != klinik.KlinikId)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(klinik);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!KlinikExists(klinik.KlinikId))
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
        return View(klinik);
    }

    // GET: KLINIKS/Delete/5
    public async Task<IActionResult> Delete(int? klinikid)
    {
        if (klinikid == null)
        {
            return NotFound();
        }

        var klinik = await _context.Klinikler
            .FirstOrDefaultAsync(m => m.KlinikId == klinikid);
        if (klinik == null)
        {
            return NotFound();
        }

        return View(klinik);
    }

    // POST: KLINIKS/Delete/5

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int klinikid)
    {
        var klinik = await _context.Klinikler.FindAsync(klinikid);

        if (klinik == null)
        {
            return NotFound();
        }



        bool hizmetVar = await _context.Hizmetler
            .AnyAsync(h => h.KlinikId == klinikid);

        bool calismaSaatiVar = await _context.KlinikCalismaSaatleri
            .AnyAsync(c => c.KlinikId == klinikid);

        bool veterinerVar = await _context.Veterinerler
            .AnyAsync(v => v.KlinikId == klinikid);

        if (hizmetVar || calismaSaatiVar || veterinerVar)
        {
            TempData["Hata"] =
                "Bu kliniğe bağlı hizmet, çalışma saati veya veteriner bulunduğu için klinik silinemez.";

            return RedirectToAction(nameof(Index));
        }

        try
        {
            _context.Klinikler.Remove(klinik);
            await _context.SaveChangesAsync();

            TempData["Basari"] = "Klinik başarıyla silindi.";
        }
        catch (DbUpdateException)
        {
            TempData["Hata"] =
                "Klinik silinemedi. İlişkili kayıtları kontrol ediniz.";
        }

        return RedirectToAction(nameof(Index));
    }


    private bool KlinikExists(int? klinikid)
    {
        return _context.Klinikler.Any(e => e.KlinikId == klinikid);
    }
}
