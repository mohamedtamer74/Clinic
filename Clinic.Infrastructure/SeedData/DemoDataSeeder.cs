using Clinic.Domain.Enums;
using Clinic.Infrastructure.DataConfig;

namespace Templete.Infrastructure.SeedData;

/// <summary>
/// Seeds a rich and realistic demo dataset so the application can be shown to a
/// client: specialties, doctors (with login accounts), patients, appointments
/// across past and upcoming dates, visits, prescriptions and invoices.
/// The seeder is idempotent: it does nothing when data already exists.
/// </summary>
public static class DemoDataSeeder
{
    private const int HistoryDays = 120;
    private const int FutureDays = 14;
    private const int ContactCount = 150;
    private const int SlotStepMinutes = 15;

    private static readonly Random Rnd = new(20261113);

    private static readonly (TimeSpan Start, TimeSpan End)[] Slots =
    {
        (new TimeSpan(8, 0, 0), new TimeSpan(12, 0, 0)),
        (new TimeSpan(12, 0, 0), new TimeSpan(16, 0, 0)),
        (new TimeSpan(16, 0, 0), new TimeSpan(20, 0, 0)),
        (new TimeSpan(20, 0, 0), new TimeSpan(23, 0, 0))
    };

    private static readonly string[] SpecialtyNames =
    {
        "طب الأطفال",
        "القلب والأوعية الدموية",
        "العظام والمفاصل",
        "الجلدية والتجميل",
        "الباطنة العامة",
        "طب الأسنان",
        "النساء والتوليد",
        "الأنف والأذن والحنجرة",
        "طب وجراحة العيون",
        "المسالك البولية",
        "الجهاز الهضمي والكبد",
        "المخ والأعصاب",
        "الصدر والجهاز التنفسي",
        "التغذية العلاجية"
    };

    private sealed record DoctorSeed(string Name, string UserName, int SpecialtyIndex, int SlotIndex, decimal ExaminationPrice);

    private static readonly DoctorSeed[] DoctorSeeds =
    {
        new("د. أحمد سمير", "dr.ahmed.samir", 0, 0, 150m),
        new("د. منى عبد الرحمن", "dr.mona.abdelrahman", 0, 1, 150m),
        new("د. خالد محمود", "dr.khaled.mahmoud", 1, 2, 300m),
        new("د. هالة فتحي", "dr.hala.fathy", 1, 3, 300m),
        new("د. مصطفى السيد", "dr.mostafa.elsayed", 2, 0, 250m),
        new("د. عمرو حسين", "dr.amr.hussein", 3, 2, 200m),
        new("د. سارة إبراهيم", "dr.sara.ibrahim", 4, 1, 200m),
        new("د. طارق عبد الله", "dr.tarek.abdelah", 5, 3, 250m),
        new("د. رانيا محمد", "dr.rania.mohamed", 6, 0, 300m),
        new("د. وائل صالح", "dr.wael.saleh", 7, 2, 250m),
        new("د. إيمان شاكر", "dr.eman.shaker", 8, 1, 250m),
        new("د. يوسف حسن", "dr.youssef.hassan", 9, 3, 300m),
        new("د. دينا مصطفى", "dr.dina.mostafa", 10, 0, 250m),
        new("د. هشام عبد العزيز", "dr.hesham.abdelaziz", 11, 2, 300m),
        new("د. نادية رشاد", "dr.nadia.rashad", 12, 1, 200m),
        new("د. سامح منصور", "dr.sameh.mansour", 13, 3, 150m)
    };

    private static readonly string[] MaleNames =
    {
        "أحمد", "محمد", "محمود", "مصطفى", "عمر", "خالد", "يوسف", "إبراهيم", "حسين", "علي",
        "هشام", "طارق", "سامح", "وائل", "عماد", "رامي", "كريم", "شريف", "عمرو", "مجدي",
        "سعيد", "أسامة", "أيمن", "نادر", "ياسر", "جمال", "عصام", "هاني", "إيهاب", "تامر"
    };

    private static readonly string[] FemaleNames =
    {
        "فاطمة", "عائشة", "منى", "هدى", "سارة", "نورهان", "أمل", "نادية", "مريم", "سلمى",
        "دينا", "رانيا", "إيمان", "هبة", "شيماء", "ياسمين", "مروة", "رشا", "غادة", "أسماء",
        "بسمة", "نرمين", "لمياء", "سعاد", "وفاء", "عبير", "ريم", "هند", "جيهان", "نهى"
    };

    private static readonly string[] FamilyNames =
    {
        "عبد الرحمن", "السيد", "حسين", "عبد الله", "إبراهيم", "محمود", "محمد", "علي", "حسن",
        "عبد العزيز", "فتحي", "زكي", "سليم", "رشاد", "شاهين", "منصور", "نصر", "صالح", "عامر",
        "شاكر", "الديب", "القاضي", "السقا", "الطوخي", "البهنساوي", "الجمل", "مرسي", "الشريف",
        "عبد الغني", "رزق", "حجازي", "الشافعي", "بدوي", "فضل", "درويش", "عبد الحميد", "لطفي", "شلبي"
    };

    private static readonly string[][] Diagnoses =
    {
        new[] { "التهاب الحلق واللوزتين", "نزلة معوية", "حساسية جلدية", "التهاب الأذن الوسطى", "ارتفاع درجة الحرارة" },
        new[] { "ارتفاع ضغط الدم", "قصور الشريان التاجي", "عدم انتظام ضربات القلب", "ضعف عضلة القلب", "ارتفاع الكوليسترول" },
        new[] { "خشونة الركبة", "انزلاق غضروفي", "تمزق الأربطة", "التهاب الأوتار", "كسر مضاعف في الساق" },
        new[] { "حب الشباب", "الإكزيما الجلدية", "الصدفية", "الفطريات الجلدية", "تساقط الشعر" },
        new[] { "التهاب المعدة", "الأنيميا", "السكري من النوع الثاني", "ارتفاع الكوليسترول", "التهاب المسالك البولية" },
        new[] { "تسوس الأسنان", "التهاب اللثة", "خلع ضرس", "حشو عصب", "تنظيف وتلميع" },
        new[] { "متابعة حمل", "تكيس المبايض", "التهاب مهبلي", "اضطراب الدورة الشهرية", "متابعة ما بعد الولادة" },
        new[] { "التهاب الجيوب الأنفية", "التهاب الأذن الوسطى", "انحراف الوتيرة", "حساسية الأنف", "التهاب الحلق المزمن" },
        new[] { "التهاب الملتحمة", "ضعف الإبصار", "جفاف العين", "المياه البيضاء", "التهاب الجفون" },
        new[] { "التهاب المسالك البولية", "حصوات الكلى", "تضخم البروستاتا", "التهاب الخصية", "البول السكري" },
        new[] { "التهاب القولون", "ارتجاع المريء", "جرثومة المعدة", "القولون العصبي", "التهاب الكبد الفيروسي" },
        new[] { "الصداع النصفي", "التهاب الأعصاب الطرفية", "تشنجات عصبية", "الدوار والاتزان", "آلام أسفل الظهر" },
        new[] { "حساسية الصدر", "التهاب الشعب الهوائية", "الربو الشعبي", "التهاب رئوي", "السعال المزمن" },
        new[] { "السمنة", "النحافة", "متابعة نظام غذائي", "الأنيميا وسوء التغذية", "متابعة تغذية رياضيين" }
    };

    private static readonly string[] Medicines =
    {
        "أموكسيسيلين 500 مجم", "باراسيتامول 500 مجم", "إيبوبروفين 400 مجم", "أوميبرازول 20 مجم",
        "ميتفورمين 500 مجم", "لوراتادين 10 مجم", "فيتامين د 50000 وحدة", "حديد + فيتامين ب12",
        "كلاريثرومايسين 500 مجم", "بانتوبرازول 40 مجم", "ديكلوفيناك جل", "سيفترياكسون 1 جم",
        "فوليك أسيد 5 مجم", "ليفوثيروكسين 50 ميكروجرام", "أوجمنتين 1 جم", "كورتيميزول كريم",
        "بيثاسول 16 مجم", "كلاريتين شراب", "سالبيوتامول بخاخ", "ديجلوكسين 0.25 مجم",
        "أملوديبين 5 مجم", "كونكور 5 مجم", "زانتاك 150 مجم", "ميتوكوبال 500 مجم"
    };

    private static readonly string[] Dosages =
    {
        "قرص كل 12 ساعة", "قرص قبل الفطار", "قرص مرتين يوميًا بعد الأكل", "5 مل 3 مرات يوميًا",
        "قرص قبل النوم", "كبسولة صباحًا", "قرص كل 8 ساعات عند اللزوم", "10 مل مرتين يوميًا"
    };

    private static readonly string[] Durations =
    {
        "5 أيام", "أسبوع", "10 أيام", "شهر", "3 أيام", "أسبوعين", "طوال فترة العلاج"
    };

    private static readonly string?[] ItemNotes =
    {
        "بعد الأكل", "على معدة فارغة", "قبل النوم", null, null, "مع كوب ماء كامل"
    };

    private static readonly string?[] VisitNotes =
    {
        "المريض بحالة جيدة، يُنصح بالمتابعة بعد أسبوعين.",
        "تم صرف العلاج اللازم مع التأكيد على تعليمات الراحة.",
        null,
        "الحالة مستقرة نسبيًا، مع ضرورة إجراء التحاليل المطلوبة."
    };

    public static async Task SeedAsync(ApplicationDbContext db, UserManager<User> userManager, string doctorPassword)
    {
        if (await db.Patients.AnyAsync())
            return;

        db.Database.SetCommandTimeout(600);

        var today = DateTime.UtcNow.Date;
        var now = DateTime.UtcNow;

        // ───────── 1) Specialties ─────────
        var specialties = SpecialtyNames.Select(n => new Specialty { ClinicId = ClinicTenant.LegacyClinicId, Name = n }).ToList();
        db.Specialties.AddRange(specialties);
        await db.SaveChangesAsync();

        // ───────── 2) Doctors (users + doctor rows + schedules) ─────────
        var doctors = new List<Doctor>();
        foreach (var (seed, index) in DoctorSeeds.Select((s, i) => (s, i)))
        {
            var (start, end) = Slots[seed.SlotIndex];

            var user = new User
            {
                Name = seed.Name,
                UserName = seed.UserName,
                Email = $"{seed.UserName}@clinic.com",
                PhoneNumber = GeneratePhone()
            };

            var result = await userManager.CreateAsync(user, doctorPassword);
            if (result.Succeeded)
                result = await userManager.AddToRoleAsync(user, AppRoles.Doctor);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Failed to create doctor user '{seed.UserName}': {errors}");
            }

            var followUpPrice = Math.Round(seed.ExaminationPrice * 0.6m / 10m) * 10m;

            var doctor = new Doctor
            {
                ClinicId = ClinicTenant.LegacyClinicId,
                UserId = user.Id,
                SpecialtyId = specialties[seed.SpecialtyIndex].Id,
                ExaminationPrice = seed.ExaminationPrice,
                FollowUpPrice = followUpPrice,
                Schedules = BuildSchedules(index, start, end)
            };

            doctors.Add(doctor);
        }

        db.Doctors.AddRange(doctors);
        await db.SaveChangesAsync();

        // ───────── 3) Contacts & Patients ─────────
        var contacts = Enumerable.Range(0, ContactCount)
            .Select(_ => new Contact { ClinicId = ClinicTenant.LegacyClinicId, PhoneNumber = GeneratePhone() })
            .ToList();

        db.Contacts.AddRange(contacts);
        await db.SaveChangesAsync();

        var patients = new List<Patient>();
        for (int i = 0; i < contacts.Count; i++)
        {
            var familyName = FamilyNames[Rnd.Next(FamilyNames.Length)];
            var members = i % 5 == 0 ? 2 : 1;

            for (int j = 0; j < members; j++)
            {
                var gender = Rnd.Next(2) == 0 ? Gender.Male : Gender.Female;
                var firstName = gender == Gender.Male
                    ? MaleNames[Rnd.Next(MaleNames.Length)]
                    : FemaleNames[Rnd.Next(FemaleNames.Length)];

                patients.Add(new Patient
                {
                    ClinicId = ClinicTenant.LegacyClinicId,
                    Name = $"{firstName} {familyName}",
                    Age = Rnd.Next(1, 86),
                    Gender = gender,
                    ContactId = contacts[i].Id
                });
            }
        }

        db.Patients.AddRange(patients);
        await db.SaveChangesAsync();

        // ───────── 4) Appointments + Visits + Prescriptions + Invoices ─────────
        db.ChangeTracker.AutoDetectChangesEnabled = false;

        const int batchSize = 400;
        var batch = new List<Appointment>();

        async Task FlushAsync()
        {
            if (batch.Count == 0)
                return;

            db.Appointments.AddRange(batch);
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();
            batch.Clear();
        }

        // ── 4.a) History (past days) ──
        for (int offset = HistoryDays; offset >= 1; offset--)
        {
            var date = today.AddDays(-offset);

            for (int di = 0; di < doctors.Count; di++)
            {
                var doctor = doctors[di];
                var schedule = doctor.Schedules.FirstOrDefault(s => s.DayOfWeek == date.DayOfWeek);
                if (schedule is null)
                    continue;

                var specialtyIndex = DoctorSeeds[di].SpecialtyIndex;
                var slotMinutes = (schedule.EndTime - schedule.StartTime).TotalMinutes;
                var capacity = (int)(slotMinutes / SlotStepMinutes);
                var total = Math.Min(Rnd.Next(3, 10), capacity);

                var queue = 0;
                for (int k = 0; k < total; k++)
                {
                    var apptTime = date.Add(schedule.StartTime).AddMinutes(Math.Round(slotMinutes * k / total));
                    var isFollowUp = Rnd.Next(100) < 30;
                    var type = isFollowUp ? AppointmentType.FollowUp : AppointmentType.New;
                    var amount = isFollowUp ? doctor.FollowUpPrice : doctor.ExaminationPrice;

                    var roll = Rnd.Next(100);
                    AppointmentStatus status;
                    InvoiceStatus invoiceStatus;
                    Visit? visit = null;
                    DateTime? checkIn = null;
                    decimal? discount = null;
                    var queueNumber = 0;

                    if (roll < 70 || roll < 78)
                    {
                        status = AppointmentStatus.Completed;
                        invoiceStatus = roll < 70 ? InvoiceStatus.Paid : InvoiceStatus.Unpaid;
                        checkIn = apptTime.AddMinutes(-Rnd.Next(0, 8));
                        queueNumber = ++queue;
                        discount = Rnd.Next(4) == 0 ? Rnd.Next(1, 5) * 10m : null;
                        visit = BuildVisit(checkIn.Value.AddMinutes(Rnd.Next(5, 31)), specialtyIndex);
                    }
                    else if (roll < 88)
                    {
                        status = AppointmentStatus.NoShow;
                        invoiceStatus = InvoiceStatus.Unpaid;
                    }
                    else if (roll < 94)
                    {
                        status = AppointmentStatus.Cancelled;
                        invoiceStatus = InvoiceStatus.Refunded;
                    }
                    else
                    {
                        status = AppointmentStatus.Cancelled;
                        invoiceStatus = InvoiceStatus.Unpaid;
                    }

                    batch.Add(BuildAppointment(
                        doctor.Id, patients,
                        apptTime, status, type, amount, discount, invoiceStatus,
                        queueNumber, checkIn, visit));

                    if (batch.Count >= batchSize)
                        await FlushAsync();
                }
            }

            await FlushAsync();
        }

        // ── 4.b) Today (busy live day) ──
        foreach (var (seed, di) in DoctorSeeds.Select((s, i) => (s, i)))
        {
            var doctor = doctors[di];
            var schedule = doctor.Schedules.FirstOrDefault(s => s.DayOfWeek == today.DayOfWeek);
            if (schedule is null)
                continue;

            var specialtyIndex = seed.SpecialtyIndex;
            var slotMinutes = (schedule.EndTime - schedule.StartTime).TotalMinutes;
            var capacity = (int)(slotMinutes / SlotStepMinutes);
            var total = Math.Min(16, capacity);

            var completedCount = Math.Min(7, total);
            var queue = 0;

            for (int k = 0; k < total; k++)
            {
                var apptTime = today.Add(schedule.StartTime).AddMinutes(Math.Round(slotMinutes * k / total));
                var isFollowUp = Rnd.Next(100) < 35;
                var type = isFollowUp ? AppointmentType.FollowUp : AppointmentType.New;
                var amount = isFollowUp ? doctor.FollowUpPrice : doctor.ExaminationPrice;

                AppointmentStatus status;
                InvoiceStatus invoiceStatus;
                Visit? visit = null;
                DateTime? checkIn = null;
                decimal? discount = null;
                var queueNumber = 0;

                if (k < completedCount)
                {
                    // The morning block: patients already examined (or missed)
                    if (k < 4)
                    {
                        status = AppointmentStatus.Completed;
                        invoiceStatus = InvoiceStatus.Paid;
                        checkIn = apptTime.AddMinutes(-Rnd.Next(0, 8));
                        queueNumber = ++queue;
                        discount = Rnd.Next(4) == 0 ? Rnd.Next(1, 5) * 10m : null;
                        visit = BuildVisit(checkIn.Value.AddMinutes(Rnd.Next(5, 31)), specialtyIndex);
                    }
                    else if (k == 4)
                    {
                        status = AppointmentStatus.Completed;
                        invoiceStatus = InvoiceStatus.Unpaid;
                        checkIn = apptTime.AddMinutes(-Rnd.Next(0, 8));
                        queueNumber = ++queue;
                        visit = BuildVisit(checkIn.Value.AddMinutes(Rnd.Next(5, 31)), specialtyIndex);
                    }
                    else if (k == 5)
                    {
                        status = AppointmentStatus.NoShow;
                        invoiceStatus = InvoiceStatus.Unpaid;
                    }
                    else
                    {
                        status = AppointmentStatus.Cancelled;
                        invoiceStatus = InvoiceStatus.Refunded;
                    }
                }
                else if (k == completedCount)
                {
                    status = AppointmentStatus.InProgress;
                    invoiceStatus = InvoiceStatus.Unpaid;
                    checkIn = now.AddMinutes(-Rnd.Next(10, 31));
                    queueNumber = ++queue;
                }
                else if (k <= completedCount + 3)
                {
                    status = AppointmentStatus.Waiting;
                    invoiceStatus = InvoiceStatus.Unpaid;
                    checkIn = now.AddMinutes(-Rnd.Next(0, 25));
                    queueNumber = ++queue;
                }
                else
                {
                    status = AppointmentStatus.Booked;
                    invoiceStatus = InvoiceStatus.Unpaid;
                }

                batch.Add(BuildAppointment(
                    doctor.Id, patients,
                    apptTime, status, type, amount, discount, invoiceStatus,
                    queueNumber, checkIn, visit));

                if (batch.Count >= batchSize)
                    await FlushAsync();
            }
        }

        await FlushAsync();

        // ── 4.c) Upcoming days (booked) ──
        for (int offset = 1; offset <= FutureDays; offset++)
        {
            var date = today.AddDays(offset);

            for (int di = 0; di < doctors.Count; di++)
            {
                var doctor = doctors[di];
                var schedule = doctor.Schedules.FirstOrDefault(s => s.DayOfWeek == date.DayOfWeek);
                if (schedule is null)
                    continue;

                var slotMinutes = (schedule.EndTime - schedule.StartTime).TotalMinutes;
                var capacity = (int)(slotMinutes / SlotStepMinutes);
                var total = Math.Min(Rnd.Next(2, 8), capacity);

                for (int k = 0; k < total; k++)
                {
                    var apptTime = date.Add(schedule.StartTime).AddMinutes(Math.Round(slotMinutes * k / total));
                    var isFollowUp = Rnd.Next(100) < 30;
                    var type = isFollowUp ? AppointmentType.FollowUp : AppointmentType.New;
                    var amount = isFollowUp ? doctor.FollowUpPrice : doctor.ExaminationPrice;

                    batch.Add(BuildAppointment(
                        doctor.Id, patients,
                        apptTime, AppointmentStatus.Booked, type, amount,
                        discount: null, InvoiceStatus.Unpaid,
                        queueNumber: 0, checkIn: null, visit: null));

                    if (batch.Count >= batchSize)
                        await FlushAsync();
                }
            }

            await FlushAsync();
        }

        await FlushAsync();
        db.ChangeTracker.AutoDetectChangesEnabled = true;

        await FixAuditDatesAsync(db);
    }

    // ─────────────────────────── Helpers ───────────────────────────

    private static List<DoctorSchedule> BuildSchedules(int doctorIndex, TimeSpan start, TimeSpan end)
    {
        var offsets = doctorIndex % 2 == 0
            ? new[] { 0, 1, 3, -2 }
            : new[] { 0, 2, -1, -3 };

        return offsets
            .Select(o => DateTime.UtcNow.Date.AddDays(o).DayOfWeek)
            .Distinct()
            .Select(day => new DoctorSchedule
            {
                DayOfWeek = day,
                StartTime = start,
                EndTime = end,
                MaxPatientsPerDay = 30
            })
            .ToList();
    }

    private static Visit BuildVisit(DateTime visitDate, int specialtyIndex)
    {
        var diagnoses = Diagnoses[specialtyIndex];

        return new Visit
        {
            VisitDate = visitDate,
            Diagnosis = diagnoses[Rnd.Next(diagnoses.Length)],
            Notes = VisitNotes[Rnd.Next(VisitNotes.Length)],
            FollowUp = new FollowUp { AllowedDays = Rnd.Next(7, 31) },
            Prescription = new Prescription { Items = BuildItems() }
        };
    }

    private static List<PrescriptionItem> BuildItems()
    {
        var count = Rnd.Next(2, 5);

        return Medicines
            .OrderBy(_ => Rnd.Next())
            .Take(count)
            .Select(name => new PrescriptionItem
            {
                MedicineName = name,
                Dosage = Dosages[Rnd.Next(Dosages.Length)],
                Duration = Durations[Rnd.Next(Durations.Length)],
                Notes = ItemNotes[Rnd.Next(ItemNotes.Length)]
            })
            .ToList();
    }

    private static Appointment BuildAppointment(
        int doctorId,
        List<Patient> patients,
        DateTime appointmentDate,
        AppointmentStatus status,
        AppointmentType type,
        decimal amount,
        decimal? discount,
        InvoiceStatus invoiceStatus,
        int queueNumber,
        DateTime? checkIn,
        Visit? visit)
    {
        var patient = patients[Rnd.Next(patients.Count)];

        var appointment = new Appointment
        {
            ClinicId = patient.ClinicId,
            PatientId = patient.Id,
            ContactId = patient.ContactId,
            DoctorId = doctorId,
            AppointmentDate = appointmentDate,
            Status = status,
            Type = type,
            QueueNumber = queueNumber,
            CheckInTime = checkIn,
            Invoice = new Invoice
            {
                PatientId = patient.Id,
                TotalAmount = amount,
                Discount = discount,
                Status = invoiceStatus
            }
        };

        if (visit is not null)
        {
            visit.PatientId = patient.Id;
            visit.DoctorId = doctorId;
            visit.Appointment = appointment;
            appointment.Visit = visit;
        }

        return appointment;
    }

    private static string GeneratePhone()
    {
        var prefixes = new[] { "010", "011", "012", "015" };
        return prefixes[Rnd.Next(prefixes.Length)] + Rnd.Next(10000000, 99999999);
    }

    /// <summary>
    /// The save interceptor overwrites <c>CreateDate</c> with the current time,
    /// so audit dates are corrected here to match the generated timeline
    /// (invoices are created on the appointment day, visits on the visit day).
    /// </summary>
    private static async Task FixAuditDatesAsync(ApplicationDbContext db)
    {
        const string linkVisitToAppointment = @"
UPDATE a SET a.VisitId = v.Id
FROM Appointments a
INNER JOIN Visits v ON v.AppointmentId = a.Id;";

        const string linkVisitToPrescription = @"
UPDATE v SET v.PrescriptionId = p.Id
FROM Visits v
INNER JOIN Prescriptions p ON p.VisitId = v.Id;";

        const string invoiceDates = @"
UPDATE i SET i.CreateDate = a.AppointmentDate, i.ModifiedDate = a.AppointmentDate
FROM Invoices i
INNER JOIN Appointments a ON a.Id = i.AppointmentId;";

        const string appointmentDates = @"
UPDATE a SET a.CreateDate = DATEADD(DAY, -2, a.AppointmentDate), a.ModifiedDate = a.AppointmentDate
FROM Appointments a;";

        const string visitDates = @"
UPDATE v SET v.CreateDate = v.VisitDate, v.ModifiedDate = v.VisitDate FROM Visits v;";

        const string prescriptionDates = @"
UPDATE p SET p.CreateDate = v.VisitDate FROM Prescriptions p
INNER JOIN Visits v ON v.Id = p.VisitId;";

        const string itemDates = @"
UPDATE pi SET pi.CreateDate = p.CreateDate FROM PrescriptionItems pi
INNER JOIN Prescriptions p ON p.Id = pi.PrescriptionId;";

        await db.Database.ExecuteSqlRawAsync(linkVisitToAppointment);
        await db.Database.ExecuteSqlRawAsync(linkVisitToPrescription);
        await db.Database.ExecuteSqlRawAsync(invoiceDates);
        await db.Database.ExecuteSqlRawAsync(appointmentDates);
        await db.Database.ExecuteSqlRawAsync(visitDates);
        await db.Database.ExecuteSqlRawAsync(prescriptionDates);
        await db.Database.ExecuteSqlRawAsync(itemDates);
    }
}
