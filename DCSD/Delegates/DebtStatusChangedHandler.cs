using SessionDiplomacyApp.Enums;
using SessionDiplomacyApp.Models;

namespace SessionDiplomacyApp.Delegates;

public delegate void DebtStatusChangedHandler(AcademicDebt debt, DebtStatus oldStatus, DebtStatus newStatus);
