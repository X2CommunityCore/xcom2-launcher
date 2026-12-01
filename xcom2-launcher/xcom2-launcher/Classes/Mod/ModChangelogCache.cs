using System.Collections.Concurrent;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using XCOM2Launcher.Classes.Helper;

namespace XCOM2Launcher.Classes.Mod
{
    public static class ModChangelogCache
    {
        private static readonly log4net.ILog Log = log4net.LogManager.GetLogger(nameof(ModChangelogCache));
        private static readonly ConcurrentDictionary<long, string> Cache = new();

        public static async Task<string> GetChangeLogAsync(long workshopID)
        {
            if (Cache.TryGetValue(workshopID, out var changelog))
            {
                return changelog;
            }

            try
            {
                using var client = new HttpClient();
                var changelogRaw = await client.GetStringAsync("https://steamcommunity.com/sharedfiles/filedetails/changelog/" + workshopID);

                var output = new StringBuilder();

                output.AppendLine(@"{\rtf1\ansi\deff0");

                foreach (Match m in RegexHelper.ChangeLogRegex().Matches(changelogRaw))
                {
                    var desc = m.Groups[2].Value.Replace("<br>", @"\n");
                    desc = WebUtility.HtmlDecode(desc);
                    desc = RegexHelper.HtmlStripRegex().Replace(desc, "").Trim();

                    if (desc.Length == 0)
                        desc = "No description.";
                    else 
                    {
                        desc = Tools.GetRtfEscapedString(desc).Replace(@"\\n", @"\par ");
                    }

                    output.AppendLine($@"\pard\li0\ul {m.Groups[1].Value.Trim()}\ul0\par\par");
                    output.AppendLine($@"\pard\li600 {desc}\par\par");
                }

                output.AppendLine("}");
                return Cache.GetOrAdd(workshopID, output.ToString());
            }
            catch (HttpRequestException ex)
            {
                Log.Warn($"Error loading changelog for Workshop Id: {workshopID}", ex);
                return @"{\rtf1\ansi\deff0 An error occurred while loading the changelog.}";
            }
        }
    }
}