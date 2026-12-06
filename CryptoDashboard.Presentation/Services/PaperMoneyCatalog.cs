namespace CryptoDashboard.Services;

/// <summary>The pattern a bill's drawing uses on its back. The drawings are simple shapes, not reproductions of any note.</summary>
public enum BillMotif
{
    Arches,
    Columns,
    Mountains,
    Waves,
    Seal,
    Building,
    Leaves,
    Skyline,
    Dome,
}

/// <summary>
/// One denomination of a currency. <see cref="Portrait"/> names the person on the front, or is empty when the note
/// shows no person. <see cref="Description"/> is the text shown in the browser, in English; it is translated through
/// the resource files. <see cref="Tint"/> and <see cref="Accent"/> colour the illustration of the bill.
/// </summary>
public sealed record Banknote(
    long Value,
    string Portrait,
    BillMotif Motif,
    string Tint,
    string Accent,
    string Description);

/// <summary>
/// A historical note: a photograph of a note that is no longer current. <see cref="Front"/> is the photograph, which
/// shows both sides when <see cref="Back"/> is null. <see cref="Back"/> is a second file for the back, when there is one.
/// </summary>
public sealed record HistoricalNote(
    string Currency,
    long Value,
    string Date,
    string Issuer,
    string Credit,
    string Source,
    string License,
    string LicenseUrl,
    string Front,
    string Description,
    string? Back = null);

/// <summary>A currency and the denominations the catalog shows for it.</summary>
/// <param name="Code">The ISO 4217 code, such as USD.</param>
/// <param name="Name">The currency's name in English.</param>
/// <param name="Country">The ISO 3166 code of the country whose flag is shown; EU for the euro.</param>
/// <param name="Issuer">The institution that issues the notes.</param>
/// <param name="Intro">What the page says about the currency and its notes.</param>
/// <param name="Banknotes">The denominations, smallest first.</param>
public sealed record Currency(
    string Code,
    string Name,
    string Country,
    string Issuer,
    string Intro,
    Banknote[] Banknotes)
{
    /// <summary>The flag as a pair of regional-indicator symbols, which browsers draw as the national flag.</summary>
    public string Flag => string.Concat(Country.Select(letter => char.ConvertFromUtf32(0x1F1E6 + (letter - 'A'))));
}

/// <summary>
/// The paper money the page shows: the ten currencies that the Bank for International Settlements counts as the most
/// traded in its triennial survey, plus the Hungarian forint. Each entry says what the notes look like and who is on them.
/// The facts were checked against the issuers' own pages and secondary sources; where those disagreed, the text leaves the detail out.
/// </summary>
public static class PaperMoneyCatalog
{
    public static readonly Currency[] Currencies =
    [
        new("USD", "US dollar", "US", "Federal Reserve System",
            "The most used currency in the world for trade and reserves. Each denomination has its own colour and portrait.",
            [
                new(1, "George Washington", BillMotif.Seal, "#2f7d4f", "#c9e7cf",
                    "The one-dollar note carries George Washington on the front and the Great Seal of the United States on the back. Its green ink gave US paper money its nickname, the greenback."),
                new(2, "Thomas Jefferson", BillMotif.Columns, "#7f8f3a", "#e9f0c4",
                    "Thomas Jefferson is on the front of the two-dollar note, which is rarely seen in everyday use. The back shows John Trumbull's painting of the Declaration of Independence."),
                new(5, "Abraham Lincoln", BillMotif.Columns, "#7a4fa3", "#e5d8f2",
                    "Abraham Lincoln is on the five-dollar note. The back shows the Lincoln Memorial in Washington, D.C."),
                new(10, "Alexander Hamilton", BillMotif.Building, "#d9833a", "#fbe3c8",
                    "Alexander Hamilton, the first Secretary of the Treasury, is on the ten-dollar note. The back shows the Treasury building."),
                new(20, "Andrew Jackson", BillMotif.Building, "#3e8a6b", "#d3efe4",
                    "Andrew Jackson is on the twenty-dollar note. The back shows the White House."),
                new(50, "Ulysses S. Grant", BillMotif.Building, "#4b78b8", "#d7e5f7",
                    "Ulysses S. Grant, the commander who later became president, is on the fifty-dollar note. The back shows the United States Capitol."),
                new(100, "Benjamin Franklin", BillMotif.Building, "#6f7a86", "#dfe4ea",
                    "Benjamin Franklin is on the hundred-dollar note, the largest denomination still printed for everyday use. The back shows Independence Hall in Philadelphia."),
            ]),

        new("EUR", "Euro", "EU", "European Central Bank",
            "Shared by the members of the euro area. The notes show no real people: each denomination uses a style of architecture, from the Classical period to the 20th century.",
            [
                new(5, "", BillMotif.Arches, "#8a8f98", "#e4e6ea",
                    "The smallest euro note. It shows a Classical design with columns and arches, and no real person."),
                new(10, "", BillMotif.Arches, "#c0583e", "#f6d9cf",
                    "The ten-euro note is themed on the Romanesque style, with round arches and thick stone walls."),
                new(20, "", BillMotif.Arches, "#3a78b0", "#d4e6f5",
                    "The twenty-euro note is themed on the Gothic style, with pointed arches and tall windows."),
                new(50, "", BillMotif.Arches, "#d98b2b", "#fbe6c4",
                    "The fifty-euro note is themed on the Renaissance, a period of balanced arches and open courtyards."),
                new(100, "", BillMotif.Arches, "#3f9a5a", "#d6f0df",
                    "The hundred-euro note is themed on the Baroque and Rococo styles, with ornate windows and curves."),
                new(200, "", BillMotif.Skyline, "#c6a22a", "#f7efc9",
                    "The two-hundred-euro note is themed on iron and glass architecture, the buildings of the 19th century that used new materials."),
                new(500, "", BillMotif.Skyline, "#6d4fa0", "#e3dbf2",
                    "The five-hundred-euro note is the largest euro denomination. It is no longer issued but remains legal tender. Its theme is 20th-century architecture."),
            ]),

        new("GBP", "Pound sterling", "GB", "Bank of England",
            "The Bank of England issues the notes for England and Wales and has printed polymer notes since 2016. Scottish and Northern Irish banks issue their own notes.",
            [
                new(5, "Winston Churchill", BillMotif.Skyline, "#7d5ba6", "#e6dcf3",
                    "Winston Churchill, the wartime prime minister, is on the five-pound note. It was the first Bank of England note printed on polymer, issued in 2016."),
                new(10, "Jane Austen", BillMotif.Leaves, "#c47a3d", "#f7e0cc",
                    "The novelist Jane Austen is on the ten-pound note, printed on polymer and issued in 2017."),
                new(20, "J. M. W. Turner", BillMotif.Waves, "#2e8b8b", "#cdeaea",
                    "The painter J. M. W. Turner is on the twenty-pound note, printed on polymer and issued in 2020."),
                new(50, "Alan Turing", BillMotif.Dome, "#b5485a", "#f5d7dc",
                    "The mathematician and codebreaker Alan Turing is on the fifty-pound note, printed on polymer and issued in 2021."),
            ]),

        new("JPY", "Japanese yen", "JP", "Bank of Japan",
            "The current series came into circulation on 3 July 2024. It has three-dimensional holographic portraits and tactile marks that help people with impaired sight tell the values apart.",
            [
                new(1000, "Shibasaburō Kitasato", BillMotif.Waves, "#3c6fa8", "#d2e2f3",
                    "The bacteriologist Shibasaburō Kitasato is on the 1,000-yen note. The back shows Katsushika Hokusai's print The Great Wave off Kanagawa."),
                new(5000, "Umeko Tsuda", BillMotif.Leaves, "#a86a3c", "#f2dfcf",
                    "Umeko Tsuda, who founded one of the first women's universities in Japan, is on the 5,000-yen note. The back shows wisteria flowers."),
                new(10000, "Eiichi Shibusawa", BillMotif.Skyline, "#7b4a2e", "#ead7c8",
                    "Eiichi Shibusawa, who helped found hundreds of companies, is on the 10,000-yen note. The back shows Tokyo Station."),
            ]),

        new("CNY", "Chinese yuan (renminbi)", "CN", "People's Bank of China",
            "The renminbi is the currency of mainland China. The fifth series is in use, and Mao Zedong appears on the front of the notes. Each back shows a landscape or a landmark.",
            [
                new(1, "Mao Zedong", BillMotif.Mountains, "#8a7d62", "#ebe5d3",
                    "The one-yuan note, the smallest denomination of the fifth series, shows Mao Zedong on the front and a landscape on the back."),
                new(5, "Mao Zedong", BillMotif.Mountains, "#4c8a6e", "#d3ebdf",
                    "The five-yuan note has Mao Zedong on the front. Its back shows a mountain landscape."),
                new(10, "Mao Zedong", BillMotif.Waves, "#3b6fa0", "#d3e3f2",
                    "The ten-yuan note has Mao Zedong on the front and a landscape on the back."),
                new(20, "Mao Zedong", BillMotif.Mountains, "#8c4a64", "#edd6e0",
                    "The twenty-yuan note has Mao Zedong on the front and a landscape on the back."),
                new(50, "Mao Zedong", BillMotif.Dome, "#a0873a", "#f0e6c6",
                    "The fifty-yuan note has Mao Zedong on the front. Its back shows the Potala Palace in Lhasa."),
                new(100, "Mao Zedong", BillMotif.Columns, "#b04a3c", "#f5d9d3",
                    "The hundred-yuan note, the largest renminbi denomination, has Mao Zedong on the front. The back shows the Great Hall of the People in Beijing, built in 1959."),
            ]),

        new("AUD", "Australian dollar", "AU", "Reserve Bank of Australia",
            "Australia was among the first countries to issue polymer banknotes, and its notes are printed on plastic. Each denomination has a different portrait on the front.",
            [
                new(5, "Queen Elizabeth II", BillMotif.Building, "#b8673a", "#f6dccb",
                    "Queen Elizabeth II is on the front of the five-dollar note. The back shows Parliament House in Canberra."),
                new(10, "Banjo Paterson and Mary Gilmore", BillMotif.Leaves, "#3f7fb5", "#d5e7f6",
                    "The ten-dollar note carries two writers, Banjo Paterson and Dame Mary Gilmore."),
                new(50, "David Unaipon", BillMotif.Leaves, "#8a6a3c", "#eadcc8",
                    "David Unaipon, an Aboriginal writer and inventor, is on the fifty-dollar note."),
                new(100, "Nellie Melba", BillMotif.Skyline, "#5b6fb0", "#d9dff2",
                    "The opera singer Dame Nellie Melba is on the hundred-dollar note."),
            ]),

        new("CAD", "Canadian dollar", "CA", "Bank of Canada",
            "Canada's Frontier series is printed on polymer. Most of its fronts show former prime ministers; the twenty-dollar note shows the reigning monarch, and the Bank has said King Charles III will replace Queen Elizabeth II on future issues.",
            [
                new(5, "Wilfrid Laurier", BillMotif.Mountains, "#3d8a4a", "#d6eedb",
                    "Wilfrid Laurier, Canada's first French-speaking prime minister, is on the five-dollar note."),
                new(10, "John A. Macdonald", BillMotif.Waves, "#6a5ea6", "#e0dcf1",
                    "Sir John A. Macdonald, the first prime minister of Canada, is on the ten-dollar note."),
                new(20, "Queen Elizabeth II", BillMotif.Mountains, "#b05b8a", "#f2d8e6",
                    "Queen Elizabeth II is on the twenty-dollar note. The Bank of Canada has said King Charles III will replace her on future issues."),
                new(50, "William Lyon Mackenzie King", BillMotif.Columns, "#2f7a86", "#cfe7ea",
                    "William Lyon Mackenzie King, the longest-serving prime minister in Canadian history, is on the fifty-dollar note."),
                new(100, "Robert Borden", BillMotif.Skyline, "#a06a2b", "#f2e2c8",
                    "Sir Robert Borden, prime minister during the First World War, is on the hundred-dollar note."),
            ]),

        new("CHF", "Swiss franc", "CH", "Swiss National Bank",
            "The ninth series, issued from 2016 to 2019, has no portraits. Each denomination shows a theme, and the designs are by the graphic designer Manuela Pfrunder. The denominations are the same as in the eighth series.",
            [
                new(10, "", BillMotif.Arches, "#c2453e", "#f6d4d1",
                    "The ten-franc note has the theme of time."),
                new(20, "", BillMotif.Arches, "#d28a2e", "#f8e3c4",
                    "The twenty-franc note has the theme of light."),
                new(50, "", BillMotif.Arches, "#3f8cb5", "#d2e8f3",
                    "The fifty-franc note has the theme of wind. It was the first denomination of the ninth series to be issued, in April 2016."),
                new(100, "", BillMotif.Waves, "#3d8f6b", "#d2eee2",
                    "The hundred-franc note has the theme of water, reflecting Switzerland's humanitarian tradition."),
                new(200, "", BillMotif.Mountains, "#7a5aa0", "#e4dbf2",
                    "The two-hundred-franc note has the theme of matter."),
                new(1000, "", BillMotif.Mountains, "#4a4f5c", "#d9dce3",
                    "The thousand-franc note, the largest Swiss denomination, has the theme of language."),
            ]),

        new("HKD", "Hong Kong dollar", "HK", "Hong Kong Monetary Authority",
            "Several banks issue Hong Kong notes under licence from the Monetary Authority. The ten-dollar note is the exception: the government issues it. The other notes are issued by HSBC, the Bank of China and Standard Chartered, with designs that are similar for each denomination.",
            [
                new(10, "", BillMotif.Skyline, "#8c6a3f", "#eee2cf",
                    "The ten-dollar note is issued by the government rather than by a bank, and it is printed on polymer."),
                new(20, "", BillMotif.Dome, "#4b8f5e", "#d5ecdc",
                    "The twenty-dollar note is issued by the three licensed banks, which use designs that are similar for each denomination."),
                new(50, "", BillMotif.Dome, "#3d6fa0", "#d4e3f1",
                    "The fifty-dollar note is issued by the three licensed banks under one shared design."),
                new(100, "", BillMotif.Dome, "#a65a3a", "#f1ddd3",
                    "The hundred-dollar note is issued by the three licensed banks and printed at the Hong Kong Note Printing Limited."),
                new(500, "", BillMotif.Skyline, "#6c4f8f", "#e2daef",
                    "The five-hundred-dollar note is issued by the three licensed banks under a design that is similar across them."),
                new(1000, "", BillMotif.Skyline, "#2f6f7d", "#d1e5ea",
                    "The thousand-dollar note is the largest denomination of the Hong Kong dollar. The three licensed banks issue it."),
            ]),

        new("SGD", "Singapore dollar", "SG", "Monetary Authority of Singapore",
            "The Portrait Series has been in circulation since 1999, and every note shows Yusof bin Ishak, Singapore's first president, on the front. Each back shows a different theme from his life.",
            [
                new(2, "Yusof bin Ishak", BillMotif.Leaves, "#5f7f3b", "#e0ebd0",
                    "Yusof bin Ishak, Singapore's first president, is on the front of the two-dollar note. The note is printed on polymer."),
                new(5, "Yusof bin Ishak", BillMotif.Leaves, "#2e8a4a", "#cfeed8",
                    "The five-dollar note is green. Its back shows a Tembusu tree from the Singapore Botanic Gardens, for the garden city theme."),
                new(10, "Yusof bin Ishak", BillMotif.Skyline, "#b8862a", "#f5e6c2",
                    "The ten-dollar note has Yusof bin Ishak on the front. It is printed on polymer."),
                new(50, "Yusof bin Ishak", BillMotif.Skyline, "#b05a3f", "#f2dcd4",
                    "The fifty-dollar note has Yusof bin Ishak on the front. It is printed on paper."),
                new(100, "Yusof bin Ishak", BillMotif.Skyline, "#c9732d", "#f7e2cf",
                    "The hundred-dollar note has Yusof bin Ishak on the front and is printed on paper."),
            ]),

        new("HUF", "Hungarian forint", "HU", "Magyar Nemzeti Bank",
            "The current series was issued from 2014 to 2017. Several of its fronts show figures from Hungarian history, and the backs show places linked to them. The 500 and 1,000 forint notes are not shown here.",
            [
                new(2000, "", BillMotif.Arches, "#4a7fb0", "#d7e6f4",
                    "The two-thousand-forint note was issued in 2017 as part of the current series."),
                new(5000, "Count István Széchenyi", BillMotif.Building, "#6b8a3a", "#e3edd2",
                    "Count István Széchenyi, the reformer of the Hungarian economy and nation, is on the five-thousand-forint note. The back shows his mansion at Nagycenk."),
                new(10000, "King Stephen", BillMotif.Dome, "#a4473f", "#f2d7d4",
                    "King Stephen, the first king of Hungary, is on the ten-thousand-forint note. The back shows a view of Esztergom."),
                new(20000, "", BillMotif.Arches, "#7b5a2f", "#eadcc8",
                    "The twenty-thousand-forint note is the highest-value note of the current series."),
            ]),
    ];

    /// <summary>
    /// Historical notes: photographs of notes that are no longer current. They are shown in their own section, and
    /// are not part of the currency browser. Each one says what it is and where its photograph comes from.
    /// </summary>
    public static readonly HistoricalNote[] HistoricalNotes =
    [
        new("CNY", 5, "1936", "Central Bank of China",
            "Wikimedia Commons, uploaded by Fake Handa (scan)", "https://commons.wikimedia.org/wiki/File:Central_Bank_of_China-1936-5_Yuan.jpg",
            "Public domain", "https://creativecommons.org/publicdomain/mark/1.0/",
            "banknotes/historical/cn-5-yuan-1936.jpg",
            "A five-yuan note of the Central Bank of China from 1936, printed by Waterlow & Sons in London. The photograph shows the front and the back on one picture. The note is no longer issued."),

        new("JPY", 1000, "Series D", "Bank of Japan",
            "Wikimedia Commons, own work", "https://commons.wikimedia.org/wiki/File:1000_Yen_banknotes_of_Japan_(Series_D)_-_A.JPG",
            "Public domain in Japan, as stated on Wikimedia Commons", "https://commons.wikimedia.org/wiki/File:1000_Yen_banknotes_of_Japan_(Series_D)_-_A.JPG",
            "banknotes/historical/jp-1000-yen-series-d-a.jpg",
            "A 1,000-yen note of a previous series, with Hideyo Noguchi on the front and cranes on the back. It is not the current 1,000-yen note, which is the one with Shibasaburō Kitasato shown above.",
            "banknotes/historical/jp-1000-yen-series-d-b.jpg"),
    ];
}
