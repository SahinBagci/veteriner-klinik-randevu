using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.ViewModels;

// Hayvan detay sayfası: hayvanın bilgileri ve aşı takvimi birlikte gösterilir.
public class EvcilHayvanDetayViewModel
{
    public required EvcilHayvan Hayvan { get; init; }
    public required AsiTakvimiDto Takvim { get; init; }
}
