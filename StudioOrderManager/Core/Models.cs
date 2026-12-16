using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace SOM
{
    public enum OrderStatus { New = 0, InProgress = 1, Review = 2, AwaitingPayment = 3, Done = 4, Cancelled = 5 }
    public enum EntryKind { Income = 0, Prepayment = 1, Expense = 2 }
    public enum GalleryCategory { Reference = 0, Sketch = 1, Final = 2, Other = 3 }
    public enum DeadlineState { None, Overdue, Today, Soon, Later }

    public static class Ids
    {
        public static string New() { return Guid.NewGuid().ToString("N"); }
    }

    [DataContract]
    public class Order
    {
        [DataMember] public string Id { get; set; }
        [DataMember] public string Title { get; set; }
        [DataMember] public string ClientId { get; set; }
        [DataMember] public string WorkType { get; set; }
        [DataMember] public string Description { get; set; }
        [DataMember] public decimal Price { get; set; }
        [DataMember] public string Currency { get; set; }
        [DataMember] public DateTime? StartDate { get; set; }
        [DataMember] public DateTime? EndDate { get; set; }
        [DataMember] public DateTime? Deadline { get; set; }
        [DataMember] public OrderStatus Status { get; set; }
        [DataMember] public List<string> Links { get; set; }
        [DataMember] public DateTime Created { get; set; }

        public Order()
        {
            Id = Ids.New();
            Title = ""; WorkType = ""; Description = ""; Currency = Money.Def;
            Links = new List<string>();
            Created = DateTime.Now;
        }

        public Order Clone()
        {
            var o = (Order)MemberwiseClone();
            o.Links = new List<string>(Links ?? new List<string>());
            return o;
        }
    }

    [DataContract]
    public class FinanceEntry
    {
        [DataMember] public string Id { get; set; }
        [DataMember] public DateTime Date { get; set; }
        [DataMember] public EntryKind Kind { get; set; }
        [DataMember] public decimal Amount { get; set; }
        [DataMember] public string Currency { get; set; }
        [DataMember] public string OrderId { get; set; }
        [DataMember] public string Note { get; set; }

        public FinanceEntry() { Id = Ids.New(); Date = DateTime.Today; Note = ""; Currency = Money.Def; }
        public FinanceEntry Clone() { return (FinanceEntry)MemberwiseClone(); }
    }

    [DataContract]
    public class Client
    {
        [DataMember] public string Id { get; set; }
        [DataMember] public string Name { get; set; }
        [DataMember] public string Phone { get; set; }
        [DataMember] public string Email { get; set; }
        [DataMember] public string Social { get; set; }
        [DataMember] public string Notes { get; set; }
        [DataMember] public DateTime Created { get; set; }

        public Client()
        {
            Id = Ids.New(); Name = ""; Phone = ""; Email = ""; Social = ""; Notes = "";
            Created = DateTime.Now;
        }
    }

    [DataContract]
    public class GalleryItem
    {
        [DataMember] public string Id { get; set; }
        [DataMember] public string FileName { get; set; }
        [DataMember] public string StoredName { get; set; }
        [DataMember] public GalleryCategory Category { get; set; }
        [DataMember] public string OrderId { get; set; }
        [DataMember] public DateTime Added { get; set; }

        public GalleryItem() { Id = Ids.New(); FileName = ""; StoredName = ""; Added = DateTime.Now; }
        public GalleryItem Clone() { return (GalleryItem)MemberwiseClone(); }
    }

    [DataContract]
    public class PriceItem
    {
        [DataMember] public string Id { get; set; }
        [DataMember] public string Name { get; set; }
        [DataMember] public string Format { get; set; }
        [DataMember] public decimal Price { get; set; }
        [DataMember] public string Currency { get; set; }
        [DataMember] public string Note { get; set; }

        public PriceItem() { Id = Ids.New(); Name = ""; Format = ""; Note = ""; Currency = Money.Def; }
    }

    [DataContract]
    public class CustomTable
    {
        [DataMember] public string Id { get; set; }
        [DataMember] public string Name { get; set; }
        [DataMember] public List<string> Columns { get; set; }
        [DataMember] public List<List<string>> Rows { get; set; }

        public CustomTable()
        {
            Id = Ids.New(); Name = "";
            Columns = new List<string>();
            Rows = new List<List<string>>();
        }
    }

    [DataContract]
    public class AppSettings
    {
        [DataMember] public string Language { get; set; }
        [DataMember] public string Currency { get; set; }   // default currency for new records
        [DataMember] public List<string> ViewCurrencies { get; set; }   // shown currencies; empty = all
        [DataMember] public int ReminderDays { get; set; }
        [DataMember] public string Theme { get; set; }   // "light" | "dark"

        public AppSettings() { Language = "en"; Currency = "USD"; ReminderDays = 3; Theme = "light"; }
    }

    [DataContract]
    public class Database
    {
        [DataMember] public int Version { get; set; }
        [DataMember] public AppSettings Settings { get; set; }
        [DataMember] public List<Order> Orders { get; set; }
        [DataMember] public List<Client> Clients { get; set; }
        [DataMember] public List<FinanceEntry> Entries { get; set; }
        [DataMember] public List<GalleryItem> Gallery { get; set; }
        [DataMember] public List<PriceItem> Prices { get; set; }
        [DataMember] public List<CustomTable> Tables { get; set; }
        [DataMember] public List<string> Dismissed { get; set; }

        public Database() { Version = 1; Normalize(); }

        // DataContract deserialization skips constructors: make sure nothing is null.
        public void Normalize()
        {
            if (Settings == null) Settings = new AppSettings();
            if (Orders == null) Orders = new List<Order>();
            if (Clients == null) Clients = new List<Client>();
            if (Entries == null) Entries = new List<FinanceEntry>();
            if (Gallery == null) Gallery = new List<GalleryItem>();
            if (Prices == null) Prices = new List<PriceItem>();
            if (Tables == null) Tables = new List<CustomTable>();
            if (Dismissed == null) Dismissed = new List<string>();
            if (Settings.ReminderDays < 0) Settings.ReminderDays = 3;
            if (string.IsNullOrEmpty(Settings.Language)) Settings.Language = "en";
            if (string.IsNullOrEmpty(Settings.Currency)) Settings.Currency = "USD";
            if (Array.IndexOf(Money.Codes, Settings.Currency) < 0) Settings.Currency = "USD";
            if (Settings.ViewCurrencies == null) Settings.ViewCurrencies = new List<string>();
            Settings.ViewCurrencies.RemoveAll(c => Array.IndexOf(Money.Codes, c) < 0);
            if (Settings.Theme != "dark") Settings.Theme = "light";
            foreach (var o in Orders)
            {
                if (o.Links == null) o.Links = new List<string>();
                if (o.Title == null) o.Title = "";
                if (o.WorkType == null) o.WorkType = "";
                if (o.Description == null) o.Description = "";
                if (Array.IndexOf(Money.Codes, o.Currency) < 0) o.Currency = Settings.Currency;
            }
            foreach (var e in Entries)
            {
                if (e.Note == null) e.Note = "";
                var oo = string.IsNullOrEmpty(e.OrderId) ? null : Orders.Find(x => x.Id == e.OrderId);
                if (oo != null) e.Currency = oo.Currency;          // a payment is always in its order's currency
                else if (Array.IndexOf(Money.Codes, e.Currency) < 0) e.Currency = Settings.Currency;
            }
            foreach (var c in Clients)
            {
                if (c.Name == null) c.Name = "";
                if (c.Phone == null) c.Phone = "";
                if (c.Email == null) c.Email = "";
                if (c.Social == null) c.Social = "";
                if (c.Notes == null) c.Notes = "";
            }
            foreach (var p in Prices)
            {
                if (p.Name == null) p.Name = "";
                if (p.Format == null) p.Format = "";
                if (p.Note == null) p.Note = "";
                if (Array.IndexOf(Money.Codes, p.Currency) < 0) p.Currency = Settings.Currency;
            }
            foreach (var t in Tables)
            {
                if (t.Columns == null) t.Columns = new List<string>();
                if (t.Rows == null) t.Rows = new List<List<string>>();
                for (int i = 0; i < t.Rows.Count; i++)
                {
                    if (t.Rows[i] == null) t.Rows[i] = new List<string>();
                    while (t.Rows[i].Count < t.Columns.Count) t.Rows[i].Add("");
                }
            }
        }
    }
}
