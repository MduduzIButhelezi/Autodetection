using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text.RegularExpressions;
using System.Xml;

class Program
{
    static void Main()
    {
        string uri = "https://172.16.201.55/ISAPI/Event/notification/alertStream";
        string user = "admin";
        string pass = "Intervid";

        HashSet<string> seenPlates = new HashSet<string>();

        ServicePointManager.ServerCertificateValidationCallback = delegate { return true; };

        HttpWebRequest req = (HttpWebRequest)WebRequest.Create(uri);
        req.Credentials = new NetworkCredential(user, pass);
        req.Method = "GET";

        Console.WriteLine("Listening for ANPR events... Press Ctrl+C to stop.");

        try
        {
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (Stream stream = resp.GetResponseStream())
            using (StreamReader reader = new StreamReader(stream))
            {
                string buffer = "";
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    buffer += line;

                    // Extract all complete <ANPR>...</ANPR> blocks
                    foreach (Match match in Regex.Matches(buffer, "<ANPR>.*?</ANPR>", RegexOptions.Singleline))
                    {
                        string anprXml = match.Value;

                        try
                        {
                            XmlDocument xmlDoc = new XmlDocument();
                            xmlDoc.LoadXml(anprXml);

                            string plate = xmlDoc.SelectSingleNode("//licensePlate")?.InnerText ?? "Unknown";
                            string vehicleBrand = xmlDoc.SelectSingleNode("//vehicleLogoRecogStrName")?.InnerText ?? "Unknown";
                            string vehicleType = xmlDoc.SelectSingleNode("//vehicleType")?.InnerText ?? "Unknown";
                            string country = xmlDoc.SelectSingleNode("//country")?.InnerText ?? "Unknown";

                            if (!seenPlates.Contains(plate))
                            {
                                seenPlates.Add(plate);
                                Console.ForegroundColor = ConsoleColor.Green;
                                Console.WriteLine($"🚗 Plate: {plate}, Vehicle: {vehicleBrand} {vehicleType}, Country: {country}");
                                Console.ResetColor();
                            }
                        }
                        catch (Exception ex)
                        {
                            Console.ForegroundColor = ConsoleColor.Red;
                            Console.WriteLine($"Failed to parse XML: {ex.Message}");
                            Console.ResetColor();
                        }
                    }

                    // Remove processed ANPR blocks from buffer
                    buffer = Regex.Replace(buffer, "<ANPR>.*?</ANPR>", "", RegexOptions.Singleline);
                }
            }
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"Error connecting to camera: {ex.Message}");
            Console.ResetColor();
        }
    }
}
