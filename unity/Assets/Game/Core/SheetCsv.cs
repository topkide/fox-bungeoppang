// 구글 시트 CSV 읽기 (docs/dev/2026-12-13-google-sheet-import.md 4절): CSV → 줄, "Sub:" 칸 나누기, 값 해석. UnityEngine 없이 테스트
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

// 한 칸: "Sub:제목" 줄 → 바로 다음 줄이 머리줄 → A · B열이 둘 다 빈 줄에서 끝
public class SheetSection
{
    public string Sheet, Tab, Title;   // Sheet = 수치 | 리소스, Title = "Sub:" 뒤
    public string[] Header = new string[0];
    public readonly List<string[]> Rows = new List<string[]>();

    public string Name => (Sheet == "리소스" ? "리소스 " : "") + Tab + " / " + Title;
    public bool Has(string col) => Array.IndexOf(Header, col) >= 0;
    // 열은 머리줄 이름으로 찾음 (순서가 바뀌거나 열이 늘어도 됨). 없는 열이면 ""
    public string Get(string[] row, string col)
    {
        int i = Array.IndexOf(Header, col);
        return i >= 0 && i < row.Length ? row[i] : "";
    }
}

public static class SheetCsv
{
    // 따옴표 안의 쉼표 · 줄바꿈 · ""(따옴표 글자) 처리, 칸마다 앞뒤 공백 지움
    public static List<string[]> Parse(string csv)
    {
        var rows = new List<string[]>();
        var row = new List<string>();
        var cell = new StringBuilder();
        bool quoted = false;
        int i = csv.Length > 0 && csv[0] == '﻿' ? 1 : 0;
        for (; i < csv.Length; i++)
        {
            char c = csv[i];
            if (quoted)
            {
                if (c != '"') cell.Append(c);
                else if (i + 1 < csv.Length && csv[i + 1] == '"') { cell.Append('"'); i++; }
                else quoted = false;
            }
            else if (c == '"') quoted = true;
            else if (c == ',') { row.Add(cell.ToString().Trim()); cell.Clear(); }
            else if (c == '\r' || c == '\n')
            {
                if (c == '\r' && i + 1 < csv.Length && csv[i + 1] == '\n') i++;
                row.Add(cell.ToString().Trim()); cell.Clear();
                rows.Add(row.ToArray()); row.Clear();
            }
            else cell.Append(c);
        }
        if (cell.Length > 0 || row.Count > 0) { row.Add(cell.ToString().Trim()); rows.Add(row.ToArray()); }
        return rows;
    }

    public static List<SheetSection> Sections(string tab, string csv, string sheet = "수치")
    {
        var list = new List<SheetSection>();
        var rows = Parse(csv);
        SheetSection cur = null;
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            string a = r.Length > 0 ? r[0] : "", b = r.Length > 1 ? r[1] : "";
            if (a.StartsWith("Sub:"))
            {
                cur = new SheetSection { Sheet = sheet, Tab = tab, Title = a.Substring(4).Trim() };
                if (i + 1 < rows.Count) cur.Header = rows[++i];
                list.Add(cur);
            }
            else if (cur == null) continue;
            else if (a == "" && b == "") cur = null;   // 칸 끝
            else cur.Rows.Add(r);
        }
        return list;
    }

    public static bool None(string v) => string.IsNullOrEmpty(v) || v == "-";

    // 화면에 보이는 모양 그대로 옴: 천 단위 쉼표를 지우고, 끝이 %면 100으로 나눔
    public static bool TryNum(string v, out double d)
    {
        d = 0;
        if (None(v)) return false;
        v = v.Replace(",", "");
        bool pct = v.EndsWith("%");
        if (pct) v = v.Substring(0, v.Length - 1);
        if (!double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out d)) return false;
        if (pct) d /= 100;
        return true;
    }

    public static bool TryBool(string v, out bool b)
    {
        b = string.Equals(v, "TRUE", StringComparison.OrdinalIgnoreCase);
        return b || string.Equals(v, "FALSE", StringComparison.OrdinalIgnoreCase);
    }
}
