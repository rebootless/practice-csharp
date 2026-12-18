using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace SOM
{
    public class Totals
    {
        public decimal Income;       // regular payments
        public decimal Prepayments;
        public decimal Expenses;
        public decimal Received { get { return Income + Prepayments; } }
        public decimal Profit { get { return Income + Prepayments - Expenses; } }
    }

    public enum NotifKind { Deadline, Start, End, Note }

    /// <summary>Where an order is in its work cycle: drives the calendar colours.</summary>
    public enum WorkPhase { NotStarted, InProgress, Finished, Cancelled }

    public class AppNotification
    {
        public string Key;
        public NotifKind Kind;
        public string OrderId;    // order notifications
        public string NoteId;     // note reminders
        public string NoteText;
        public DeadlineState State;
        public DateTime Deadline;   // the date the notification is about (deadline / start / planned end / note date)
        public int Days;   // negative = overdue
    }

    public class SearchHit
    {
        public string Type;    // order, client, gallery, finance, price, table
        public string Id;
        public string Title;
        public string Detail;
    }

    public static class Logic
    {
        static Database D { get { return Store.Data; } }

        // ---- lookups ----
        public static Order FindOrder(string id)
        {
            return string.IsNullOrEmpty(id) ? null : D.Orders.FirstOrDefault(o => o.Id == id);
        }

        public static Client FindClient(string id)
        {
            return string.IsNullOrEmpty(id) ? null : D.Clients.FirstOrDefault(c => c.Id == id);
        }

        public static string ClientName(string id)
        {
            var c = FindClient(id);
            return c == null ? "" : c.Name;
        }

        public static string OrderTitle(string id)
        {
            var o = FindOrder(id);
            return o == null ? "" : o.Title;
        }

        // ---- money ----
        /// <summary>Everything received for the order (prepayments + payments). Expenses are not counted.</summary>
        public static decimal Paid(string orderId)
        {
            return D.Entries.Where(e => e.OrderId == orderId && e.Kind != EntryKind.Expense).Sum(e => e.Amount);
        }

        public static Dictionary<string, decimal> PaidMap()
        {
            return D.Entries.Where(e => e.Kind != EntryKind.Expense && !string.IsNullOrEmpty(e.OrderId))
                .GroupBy(e => e.OrderId).ToDictionary(g => g.Key, g => g.Sum(e => e.Amount));
        }

        public static decimal Remaining(Order o) { return o.Price - Paid(o.Id); }

        /// <summary>month == null means the whole year. Profit is by payment date.</summary>
        public static Totals TotalsFor(int year, int? month, int? day, string cur)
        {
            var t = new Totals();
            foreach (var e in D.Entries)
            {
                if (e.Currency != cur) continue;
                if (e.Date.Year != year) continue;
                if (month.HasValue && e.Date.Month != month.Value) continue;
                if (day.HasValue && e.Date.Day != day.Value) continue;
                if (e.Kind == EntryKind.Income) t.Income += e.Amount;
                else if (e.Kind == EntryKind.Prepayment) t.Prepayments += e.Amount;
                else t.Expenses += e.Amount;
            }
            return t;
        }

        /// <summary>All time.</summary>
        public static Totals TotalsAll(string cur)
        {
            var t = new Totals();
            foreach (var e in D.Entries)
            {
                if (e.Currency != cur) continue;
                if (e.Kind == EntryKind.Income) t.Income += e.Amount;
                else if (e.Kind == EntryKind.Prepayment) t.Prepayments += e.Amount;
                else t.Expenses += e.Amount;
            }
            return t;
        }

        public static List<int> Years()
        {
            var ys = new HashSet<int>(D.Entries.Select(e => e.Date.Year));
            ys.Add(DateTime.Today.Year);
            return ys.OrderByDescending(y => y).ToList();
        }

        // ---- deadlines ----
        public static bool IsActive(Order o)
        {
            return o.Status != OrderStatus.Done && o.Status != OrderStatus.Cancelled;
        }

        public static DeadlineState StateOf(Order o, DateTime today)
        {
            if (!IsActive(o) || !o.Deadline.HasValue) return DeadlineState.None;
            return StateOfDate(o.Deadline.Value, today);
        }

        public static DeadlineState StateOfDate(DateTime date, DateTime today)
        {
            int days = (date.Date - today.Date).Days;
            if (days < 0) return DeadlineState.Overdue;
            if (days == 0) return DeadlineState.Today;
            if (days <= D.Settings.ReminderDays) return DeadlineState.Soon;
            return DeadlineState.Later;
        }

        public static WorkPhase PhaseOf(Order o)
        {
            switch (o.Status)
            {
                case OrderStatus.Done: return WorkPhase.Finished;
                case OrderStatus.Cancelled: return WorkPhase.Cancelled;
                case OrderStatus.New: return WorkPhase.NotStarted;
                default: return WorkPhase.InProgress;
            }
        }

        /// <summary>First and last calendar day of the order's work span (start..end, falling back to the deadline).</summary>
        public static bool SpanOf(Order o, out DateTime from, out DateTime to)
        {
            from = to = default(DateTime);
            DateTime? a = o.StartDate ?? o.EndDate ?? o.Deadline;
            DateTime? b = o.EndDate ?? o.StartDate ?? o.Deadline;
            if (!a.HasValue || !b.HasValue) return false;
            from = a.Value.Date; to = b.Value.Date;
            if (to < from) { var t = from; from = to; to = t; }
            return true;
        }

        /// <summary>Keeps dates and status consistent when the status changes: started work gets a start date, finished work an end date.</summary>
        public static void SyncDatesWithStatus(Order o, OrderStatus previous, DateTime today)
        {
            if (o.Status == previous) return;
            if ((o.Status == OrderStatus.InProgress || o.Status == OrderStatus.Review || o.Status == OrderStatus.AwaitingPayment) && !o.StartDate.HasValue)
                o.StartDate = today.Date;
            if (o.Status == OrderStatus.Done)
            {
                if (!o.EndDate.HasValue) o.EndDate = today.Date;
                if (!o.StartDate.HasValue) o.StartDate = o.EndDate;
            }
            if (o.StartDate.HasValue && o.EndDate.HasValue && o.EndDate.Value < o.StartDate.Value) o.EndDate = o.StartDate;
        }

        static string DateKey(DateTime d) { return d.ToString("yyyyMMdd", CultureInfo.InvariantCulture); }

        /// <summary>Reminders: order deadlines, work that should have started, planned ends, and notes marked "remind".</summary>
        public static List<AppNotification> Notifications(DateTime today)
        {
            var list = new List<AppNotification>();
            foreach (var o in D.Orders)
            {
                if (!IsActive(o)) continue;

                if (o.Deadline.HasValue)
                {
                    var st = StateOfDate(o.Deadline.Value, today);
                    string key = o.Id + "|" + DateKey(o.Deadline.Value);   // original key format: old dismissals stay valid
                    if (st != DeadlineState.Later && !D.Dismissed.Contains(key))
                        list.Add(new AppNotification { Key = key, Kind = NotifKind.Deadline, OrderId = o.Id, State = st,
                            Deadline = o.Deadline.Value.Date, Days = (o.Deadline.Value.Date - today.Date).Days });
                }
                // work not started yet although its start date has come (or is near)
                if (o.StartDate.HasValue && o.Status == OrderStatus.New)
                {
                    var st = StateOfDate(o.StartDate.Value, today);
                    string key = o.Id + "|S|" + DateKey(o.StartDate.Value);
                    if (st != DeadlineState.Later && !D.Dismissed.Contains(key))
                        list.Add(new AppNotification { Key = key, Kind = NotifKind.Start, OrderId = o.Id, State = st,
                            Deadline = o.StartDate.Value.Date, Days = (o.StartDate.Value.Date - today.Date).Days });
                }
                // planned end of the work (skipped when it is the same day as the deadline: one reminder is enough)
                if (o.EndDate.HasValue && !(o.Deadline.HasValue && o.Deadline.Value.Date == o.EndDate.Value.Date))
                {
                    var st = StateOfDate(o.EndDate.Value, today);
                    string key = o.Id + "|E|" + DateKey(o.EndDate.Value);
                    if (st != DeadlineState.Later && !D.Dismissed.Contains(key))
                        list.Add(new AppNotification { Key = key, Kind = NotifKind.End, OrderId = o.Id, State = st,
                            Deadline = o.EndDate.Value.Date, Days = (o.EndDate.Value.Date - today.Date).Days });
                }
            }
            foreach (var n in D.Notes)
            {
                if (!n.Remind) continue;
                int days = (n.Date.Date - today.Date).Days;
                if (days < 0 || days > D.Settings.ReminderDays) continue;   // a past note is not a task any more
                string key = n.Id + "|" + DateKey(n.Date);
                if (D.Dismissed.Contains(key)) continue;
                list.Add(new AppNotification { Key = key, Kind = NotifKind.Note, NoteId = n.Id, NoteText = n.Text,
                    State = days == 0 ? DeadlineState.Today : DeadlineState.Soon, Deadline = n.Date.Date, Days = days });
            }
            return list.OrderBy(n => n.Deadline).ThenBy(n => n.Kind).ToList();
        }

        public static List<CalendarNote> NotesOn(DateTime date)
        {
            return D.Notes.Where(n => n.Date.Date == date.Date).OrderBy(n => n.Created).ToList();
        }

        // ---- order / client / gallery operations ----
        public static Order Duplicate(Order src)
        {
            var c = src.Clone();
            c.Id = Ids.New();
            c.Title = src.Title + " " + Loc.T("CopySuffix");
            c.Status = OrderStatus.New;
            c.Created = DateTime.Now;
            D.Orders.Add(c);
            Store.Save();
            return c;
        }

        public static void DeleteOrder(Order o)
        {
            foreach (var g in D.Gallery.Where(x => x.OrderId == o.Id).ToList())
            {
                Store.DeleteStoredFile(g);
                D.Gallery.Remove(g);
            }
            D.Entries.RemoveAll(e => e.OrderId == o.Id);
            D.Dismissed.RemoveAll(k => k.StartsWith(o.Id + "|", StringComparison.Ordinal));
            D.Orders.Remove(o);
            Store.Save();
        }

        public static void DeleteClient(Client c)
        {
            foreach (var o in D.Orders.Where(x => x.ClientId == c.Id)) o.ClientId = null;
            D.Clients.Remove(c);
            Store.Save();
        }

        public static void DeleteGalleryItem(GalleryItem g)
        {
            Store.DeleteStoredFile(g);
            D.Gallery.Remove(g);
            Store.Save();
        }

        /// <summary>Finds a client by name (case-insensitive) or creates one. Empty name -> null.</summary>
        public static string ClientIdForName(string name)
        {
            name = (name ?? "").Trim();
            if (name.Length == 0) return null;
            var c = D.Clients.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.CurrentCultureIgnoreCase));
            if (c == null)
            {
                c = new Client { Name = name };
                D.Clients.Add(c);
            }
            return c.Id;
        }

        // ---- global search ----
        static bool Match(string[] tokens, string haystack)
        {
            foreach (var t in tokens)
                if (haystack.IndexOf(t, StringComparison.CurrentCultureIgnoreCase) < 0) return false;
            return true;
        }

        public static List<SearchHit> Search(string query)
        {
            var hits = new List<SearchHit>();
            var tokens = (query ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length == 0) return hits;

            foreach (var o in D.Orders)
            {
                string h = string.Join(" ", new[] { o.Title, o.WorkType, o.Description, string.Join(" ", o.Links),
                    ClientName(o.ClientId), Loc.Status(o.Status) });
                if (Match(tokens, h))
                    hits.Add(new SearchHit { Type = "order", Id = o.Id, Title = o.Title,
                        Detail = (ClientName(o.ClientId) + " · " + Loc.Status(o.Status)).Trim(' ', '·') });
            }
            foreach (var c in D.Clients)
            {
                string h = string.Join(" ", new[] { c.Name, c.Phone, c.Email, c.Social, c.Notes });
                if (Match(tokens, h))
                    hits.Add(new SearchHit { Type = "client", Id = c.Id, Title = c.Name,
                        Detail = string.Join(" · ", new[] { c.Phone, c.Email, c.Social }.Where(s => s.Length > 0)) });
            }
            foreach (var g in D.Gallery)
            {
                string h = string.Join(" ", new[] { g.FileName, Loc.Cat(g.Category), OrderTitle(g.OrderId) });
                if (Match(tokens, h))
                    hits.Add(new SearchHit { Type = "gallery", Id = g.Id, Title = g.FileName,
                        Detail = (Loc.Cat(g.Category) + " · " + OrderTitle(g.OrderId)).Trim(' ', '·') });
            }
            foreach (var e in D.Entries)
            {
                string h = string.Join(" ", new[] { e.Note, OrderTitle(e.OrderId), Loc.Kind(e.Kind),
                    e.Amount.ToString(CultureInfo.InvariantCulture), Loc.Date(e.Date) });
                if (Match(tokens, h))
                    hits.Add(new SearchHit { Type = "finance", Id = e.Id,
                        Title = Loc.Kind(e.Kind) + ": " + Money.Fmt(e.Amount, e.Currency),
                        Detail = (Loc.Date(e.Date) + " · " + OrderTitle(e.OrderId) + " · " + e.Note).Trim(' ', '·') });
            }
            foreach (var p in D.Prices)
            {
                string h = string.Join(" ", new[] { p.Name, p.Format, p.Note });
                if (Match(tokens, h))
                    hits.Add(new SearchHit { Type = "price", Id = p.Id, Title = p.Name,
                        Detail = (p.Format + " · " + Money.Fmt(p.Price, p.Currency)).Trim(' ', '·') });
            }
            foreach (var n in D.Notes)
            {
                if (Match(tokens, n.Text + " " + Loc.Date(n.Date)))
                    hits.Add(new SearchHit { Type = "note", Id = n.Id, Title = n.Text.Replace("\r", " ").Replace("\n", " "), Detail = Loc.Date(n.Date) });
            }
            return hits.Take(300).ToList();
        }
    }

    public static class Money
    {
        public static readonly string[] Codes = { "UAH", "RUB", "USD", "EUR", "KZT" };

        /// <summary>Default currency for new records.</summary>
        public static string Def { get { return Store.Data == null ? "USD" : Store.Data.Settings.Currency; } }

        public static string Num(decimal v) { return v.ToString("#,##0.##", Loc.Culture); }

        public static string Fmt(decimal v, string cur) { return Num(v) + " " + cur; }

        /// <summary>Is this currency selected in the view filter? (empty selection = all)</summary>
        public static bool Visible(string cur)
        {
            var v = Store.Data.Settings.ViewCurrencies;
            return v == null || v.Count == 0 || v.Contains(cur);
        }

        /// <summary>Currencies to show: selected ones that appear in 'used'; if none, one fallback so cards still show 0.</summary>
        public static List<string> Present(IEnumerable<string> used)
        {
            var set = new HashSet<string>(used.Where(c => c != null));
            var list = Codes.Where(c => set.Contains(c) && Visible(c)).ToList();
            if (list.Count == 0) list.Add(Visible(Def) ? Def : (Codes.FirstOrDefault(Visible) ?? Def));
            return list;
        }

        /// <summary>Currencies used anywhere in the data and allowed by the filter.</summary>
        public static List<string> Present()
        {
            var d = Store.Data;
            return Present(d.Orders.Select(o => o.Currency).Concat(d.Entries.Select(e => e.Currency)));
        }

        /// <summary>One formatted value per currency, joined by sep.</summary>
        public static string Multi(IEnumerable<string> codes, Func<string, decimal> f, string sep)
        {
            return string.Join(sep, codes.Select(c => Fmt(f(c), c)));
        }

        /// <summary>Accepts "12,5" and "12.5".</summary>
        public static bool TryParse(string s, out decimal v)
        {
            v = 0;
            if (string.IsNullOrWhiteSpace(s)) return false;
            s = s.Trim().Replace(" ", "").Replace(" ", "").Replace(',', '.');
            return decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out v);
        }
    }

    public static class Csv
    {
        static string Q(string s)
        {
            return "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";
        }

        /// <summary>UTF-8 with BOM and ';' separator: opens correctly in Excel.</summary>
        public static void Write(string path, IEnumerable<string> header, IEnumerable<IEnumerable<string>> rows)
        {
            var sb = new StringBuilder();
            sb.Append(string.Join(";", header.Select(Q))).Append("\r\n");
            foreach (var r in rows) sb.Append(string.Join(";", r.Select(Q))).Append("\r\n");
            System.IO.File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
        }
    }
}
