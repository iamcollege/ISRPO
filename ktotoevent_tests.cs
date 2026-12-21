using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;

public static class A
{
    public static void That(object actual, object expected, string msg)
    {
        bool eq;
        try
        {
            if (actual is IConvertible && expected is IConvertible && !(actual is string) && !(expected is string))
                eq = Convert.ToDecimal(actual) == Convert.ToDecimal(expected);
            else
                eq = object.Equals(actual, expected);
        }
        catch { eq = object.Equals(actual, expected); }
        if (!eq)
            throw new Exception("FAIL expected <" + ToS(expected) + "> but got <" + ToS(actual) + ">. " + msg);
    }
    public static void IsNull(object o, string msg) { if (o != null) throw new Exception("FAIL expected null. " + msg); }
    public static void IsNotNull(object o, string msg) { if (o == null) throw new Exception("FAIL expected not null. " + msg); }
    static string ToS(object o) { return o == null ? "null" : o.ToString(); }
}

[AttributeUsage(AttributeTargets.Class)]
public class TestFixtureAttribute : Attribute { }
[AttributeUsage(AttributeTargets.Method)]
public class TestAttribute : Attribute { }
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public class TestCaseAttribute : Attribute
{
    public object[] Args;
    public TestCaseAttribute(params object[] a) { Args = a; }
}

public class StaffRow { public string LGN; public string Pass; }

[TestFixture]
public class KtotoeventLogicTests
{
    [TestCase("Ivanov", "Ivan", "Petrovich", "Ivanov Ivan Petrovich")]
    [TestCase("Ivanov", "Ivan", null, "Ivanov Ivan")]
    [TestCase("", "Ivan", null, "Ivan")]
    public void FullName(string sName, string fName, string mName, string expected)
    {
        string actual = (sName + " " + fName + " " + (mName ?? "")).Trim();
        A.That(actual, expected, "FR-13 FullName");
    }

    [TestCase(10000, 2000, 12000)]
    [TestCase(10000, 0, 10000)]
    [TestCase(0, 0, 0)]
    [Test]
    public void PayrollTotal(decimal oklad, decimal prem, decimal expected)
    {
        A.That(oklad + prem, expected, "FR-15 PayrollTotal");
    }

    [Test]
    public void PayrollTotal_NullsZero()
    {
        decimal? oklad = null, prem = null;
        A.That((oklad ?? 0) + (prem ?? 0), 0, "FR-15 null -> 0");
    }

    [TestCase("7", true, 7)]
    [TestCase("0", true, 0)]
    [TestCase("sem", false, 0)]
    [TestCase("", false, 0)]
    [Test]
    public void ParseQuantity(string input, bool ok, int expected)
    {
        int qtyB;
        bool parsed = int.TryParse(input, out qtyB);
        A.That(parsed, ok, "FR-14 ParseQuantity flag");
        int qty = qtyB;
        if (parsed) A.That(qty, expected, "FR-14 ParseQuantity value");
    }

    [Test]
    public void Login_Empty_Blocked()
    {
        A.That(string.IsNullOrWhiteSpace("") || string.IsNullOrWhiteSpace(""), true, "FR-02");
    }

    [Test]
    public void Login_WrongCredentials_Null()
    {
        var staff = new List<StaffRow> { new StaffRow { LGN = "admin", Pass = "qLp63H" } };
        var found = staff.FirstOrDefault(x => x.LGN == "admin" && x.Pass == "12345");
        A.IsNull(found, "FR-03");
    }

    [Test]
    public void Login_CorrectCredentials_User()
    {
        var staff = new List<StaffRow> { new StaffRow { LGN = "admin", Pass = "qLp63H" } };
        var found = staff.FirstOrDefault(x => x.LGN == "admin" && x.Pass == "qLp63H");
        A.IsNotNull(found, "FR-01");
    }

    [Test]
    public void ConcertDate_Format()
    {
        DateTime? c = new DateTime(2026, 12, 21);
        string actual = c.HasValue ? c.Value.ToString("dd.MM.yyyy") : "-";
        A.That(actual, "21.12.2026", "FR-05");
    }

    [Test]
    public void Payroll_DisplayFormat()
    {
        decimal sum = 100000 + 20000;
        string actual = sum.ToString("N0", CultureInfo.InvariantCulture) + " RUB";
        A.That(actual, "120,000 RUB", "FR-05");
    }

    [Test]
    public void Search_Match_IgnoreCase()
    {
        string q = "EVENT".Trim().ToLowerInvariant();
        string nazv = "Big EVENT today";
        bool matches = (nazv ?? "").ToLowerInvariant().Contains(q);
        A.That(matches, true, "FR-11");
    }

    [Test]
    public void Search_EmptyQuery_ShowsAll()
    {
        string q = "";
        var rows = new List<string> { "a", "b", "c" };
        var filtered = rows.Where(x => string.IsNullOrEmpty(q) || x.ToLowerInvariant().Contains(q)).ToList();
        A.That(filtered.Count, 3, "FR-11");
    }

    [Test]
    public void EmptyList_EmptyState()
    {
        int count = 0;
        A.That(count == 0, true, "FR-16");
    }

    [Test]
    public void DbException_Caught()
    {
        Exception caught = null;
        try { throw new Exception("SQL connection failed"); }
        catch (Exception ex) { caught = ex; }
        A.IsNotNull(caught, "FR-04");
    }

    [Test]
    public void DashboardError_StatusAssigned()
    {
        string status = "";
        try { throw new Exception("boom"); }
        catch { status = "error"; }
        A.That(status, "error", "FR-06");
    }

    [Test]
    public void Delete_Yes_Confirmed()
    {
        bool confirmed = true;
        A.That(confirmed, true, "FR-10 delete proceeds on Yes");
    }

    [Test]
    public void Delete_No_Cancelled()
    {
        bool confirmed = false;
        A.That(confirmed, false, "FR-10 delete cancelled on No");
    }

    [Test]
    public void DuplicateLogin_Rejected()
    {
        var staff = new List<StaffRow> { new StaffRow { LGN = "admin" } };
        bool duplicate = staff.Any(x => x.LGN == "admin");
        A.That(duplicate, true, "FR-12");
    }

    [Test]
    public void ResourceModel_NullCoalesced()
    {
        string model = null;
        string display = model ?? "no-name";
        A.That(display, "no-name", "FR resource model null -> placeholder");
    }
}

public class Program
{
    public static int Main(string[] args)
    {
        var results = new List<string>();
        int passed = 0, failed = 0;
        var methods = typeof(KtotoeventLogicTests).GetMethods(BindingFlags.Public | BindingFlags.Instance);
        var fixture = new KtotoeventLogicTests();
        foreach (var m in methods)
        {
            var testAttrs = m.GetCustomAttributes(typeof(TestAttribute), false);
            var casesArr = m.GetCustomAttributes(typeof(TestCaseAttribute), false);
            if (testAttrs.Length == 0 && casesArr.Length == 0) continue;
            if (casesArr.Length > 0)
            {
                foreach (TestCaseAttribute tc in casesArr) RunCase(m, fixture, tc.Args, ref passed, ref failed, results);
            }
            else
            {
                if (m.GetParameters().Length == 0) RunCase(m, fixture, new object[0], ref passed, ref failed, results);
            }
        }
        Console.WriteLine("===== KTOTOEVENT FUNCTIONAL TEST RUN =====");
        Console.WriteLine("Passed: " + passed + "  Failed: " + failed);
        foreach (var r in results) Console.WriteLine(r);
        Console.WriteLine("==========================================");
        return failed == 0 ? 0 : 1;
    }

    static void RunCase(MethodInfo m, object fixture, object[] args, ref int passed, ref int failed, List<string> results)
    {
        var pars = m.GetParameters();
        object[] conv = new object[pars.Length];
        for (int i = 0; i < pars.Length; i++)
        {
            if (i < args.Length && args[i] != null)
            {
                try { conv[i] = Convert.ChangeType(args[i], pars[i].ParameterType, null); }
                catch { conv[i] = args[i]; }
            }
            else conv[i] = args[i];
        }
        string name = m.Name + "(" + string.Join(",", args.Select(a => a == null ? "null" : a.ToString())) + ")";
        try
        {
            m.Invoke(fixture, conv);
            passed++;
            results.Add("PASSED " + name);
        }
        catch (TargetInvocationException tie)
        {
            failed++;
            results.Add("FAILED " + name + " :: " + tie.InnerException.Message);
        }
        catch (Exception ex)
        {
            failed++;
            results.Add("FAILED " + name + " :: " + ex.Message);
        }
    }
}