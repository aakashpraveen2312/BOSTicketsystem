using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using BOS_TicketSystem.Models;
using System.Web.Security;

namespace BOS_TicketSystem.Controllers
{
    public class LoginController : Controller
    {
        // GET: Login
        public ActionResult Index()
        {

            return View();
        }
            
        [HttpPost]

        public  ActionResult Index(string U_EMAILID, string U_PASSWORD, string U_DOMAIN, Login model)
        {
            string AuthKey = ConfigurationManager.AppSettings["Authkey"];
            var LogInurl = ConfigurationManager.AppSettings["LOGIN"];
            object content = "StrUserid=" + U_EMAILID + "&strPassword=" + U_PASSWORD + "&domain=" + U_DOMAIN;
            string urll = LogInurl + "?" + content;

            try
            {
                var request = new HttpRequestMessage
                {
                    RequestUri = new Uri(urll),
                    Method = HttpMethod.Get,
                    Headers = {
                        { "X-Version", "1" }, // HERE IS HOW TO ADD HEADERS,
                        { HttpRequestHeader.Authorization.ToString(), AuthKey },
                        { HttpRequestHeader.Accept.ToString(), "application/json, application/xml" },
                        { HttpRequestHeader.ContentType.ToString(), "application/json" },  //use this content type if you want to send more than one content type
                    },
                };
                HttpClientHandler handler = new HttpClientHandler();
                handler.ServerCertificateCustomValidationCallback += (sender, cert, chain, sslPolicyErrors) => { return true; };
                HttpClient client = new HttpClient(handler);

                client.DefaultRequestHeaders.Add("Authorization", "Custom " + AuthKey);
                // client.DefaultRequestHeaders.Add("Authorization", AuthKey);

                var responseTask = client.SendAsync(request).GetAwaiter().GetResult();
                if (responseTask.IsSuccessStatusCode)
                {
                    var responseContent = responseTask.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                    var Response = JsonConvert.DeserializeObject<APIResponseLogin>(responseContent);

                    string errormessage = Response.Message;
                    string Status = Response.Status;
                    Session["APIKEY"] = Response.APIkey;
                    if (Status == "Y")
                    {
                        var data = Response.Data[0];
                        string role = data.U_RCODE;

                        // Common session assignments
                        Session["DOMAIN"] = data.U_DOMAIN;
                        Session["UserName"] = data.U_USERNAME;
                        Session["UserRole"] = data.U_RCODE;
                        Session["EmailId"] = data.U_EMAILID;
                        Session["UserRECID"] = data.U_RECID;
                        Session["CompanyID"] = data.U_CRECID;
                        int CompanyID = data.U_CRECID;

                            //await Info(CompanyID);
                            return RedirectToAction("LocationList", "Location");

                    }

                    else
                    {
                        TempData["ErrorMessage"] = " Invalid User name or Password";
                    }

                }

            }
            catch (Exception ex)
            {
                Console.WriteLine($"Exception occurred: {ex.Message}");
                TempData["ErrorMessage"] = " Invalid User name or Password";
            }
            return View();

        }

        public ActionResult Logout()
            {
                // Clear the session
                Session.Abandon();
                Session.Clear();
                FormsAuthentication.SignOut();

                // Set the cache control to prevent browser from caching the page
                Response.Cache.SetExpires(DateTime.UtcNow.AddDays(-1));
                Response.Cache.SetCacheability(HttpCacheability.NoCache);
                Response.Cache.SetNoStore();

                return RedirectToAction("Index", "Login");
            }


        }
    }



   