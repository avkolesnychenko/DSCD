using SessionDiplomacyApp.Enums;
using SessionDiplomacyApp.Models;

namespace SessionDiplomacyApp;

public class Program
{
    public static void Main(string[] args)
    {
        CrisisDiplomacyDepartment department = new CrisisDiplomacyDepartment("Департамент сесійної кризової дипломатії");

        ExcuseDiplomat diplomat = new ExcuseDiplomat(1, "Остап", "Бендеренко", DiplomatRank.Ambassador, 90);
        department.HireDiplomat(diplomat);
        Excuse excuse = diplomat.InventExcuse("Ноутбук згорів разом з лабораторною", ExcuseType.TechnicalFailure, 70);

        DeanOffice deanOffice = new DeanOffice("Факультет програмної інженерії та бізнесу", "Строгий Петро Іванович", 8);

        Student student = new Student("Микола", "Забувко", "621п", 2);
        deanOffice.RegisterStudent(student);
        department.AcceptClient(student);
        AcademicDebt debt = student.AddDebt("Об'єктно-орієнтоване програмування", DebtType.Lab, new DateTime(2026, 12, 20));

        Negotiation negotiation = department.OpenNegotiation(diplomat.Id, deanOffice, student, new[] { debt });
        negotiation.Start();
        bool success = negotiation.PresentExcuse(excuse);

        Console.WriteLine(negotiation.PrintToDisplay());
        Console.WriteLine(success ? "Деканат переконано!" : "Деканат не повірив.");
    }
}
