using BOS_TicketSystem.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;

namespace BOS_TicketSystem.Controllers
{
    public class CompanyinfoController : Controller
    {
        // GET: Companyinfo
     
        [HttpGet]
        public async Task<ActionResult> Index()
        {
            if (Session["UserName"] != null)
            {
                string userName = Session["UserName"].ToString();
                ViewBag.UserName = userName;
            }
            CompanyInfo companyinfo = null;

            string AuthKey = ConfigurationManager.AppSettings["Authkey"];
            string APIKey = Session["APIKEY"].ToString();
            string Weburl = ConfigurationManager.AppSettings["COMPANYINFOGET"];

            string Url = Weburl + "?CmpRECID=" + Session["CompanyId"];

            try
            {
                using (HttpClientHandler handler = new HttpClientHandler())
                {
                    handler.ServerCertificateCustomValidationCallback += (sender, cert, chain, sslPolicyErrors) => true;
                    using (HttpClient client = new HttpClient(handler))
                    {
                        client.DefaultRequestHeaders.Add("ApiKey", APIKey);
                        client.DefaultRequestHeaders.Add("Authorization", AuthKey);
                        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                        var response = await client.GetAsync(Url);
                        if (response.IsSuccessStatusCode)
                        {
                            var jsonString = await response.Content.ReadAsStringAsync();
                            var rootObjects = JsonConvert.DeserializeObject<ApiResponseInfo>(jsonString);
                            if (rootObjects?.Data != null && rootObjects.Data.Count > 0)
                            {
                                companyinfo = rootObjects.Data.FirstOrDefault();

                                if (!string.IsNullOrEmpty(companyinfo?.C_GSTATTACHEMENT))
                                {
                                    ViewBag.imageGst = companyinfo.C_GSTATTACHEMENT;

                                }

                                if (!string.IsNullOrEmpty(companyinfo?.C_TINATTACHEMENT))
                                {
                                    ViewBag.imageTin = companyinfo.C_TINATTACHEMENT;
                                }

                                if (!string.IsNullOrEmpty(companyinfo?.C_PANATTACHEMENT))
                                {
                                    ViewBag.imagePan = companyinfo.C_PANATTACHEMENT;
                                }

                                if (!string.IsNullOrEmpty(companyinfo?.C_AUTHORIZESIGNATURE))
                                {
                                    ViewBag.imageSign = companyinfo.C_AUTHORIZESIGNATURE;
                                }

                                if (!string.IsNullOrEmpty(companyinfo?.C_HEADERIMAGE))
                                {
                                    ViewBag.imageHeader = companyinfo.C_HEADERIMAGE;
                                }

                                if (!string.IsNullOrEmpty(companyinfo?.C_FOOTERIMAGE))
                                {
                                    ViewBag.imageFooter = companyinfo.C_FOOTERIMAGE;
                                }
                            }
                            return View(companyinfo);
                        }
                        else
                        {
                            ModelState.AddModelError(string.Empty, "Error: " + response.ReasonPhrase);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, "Exception occurred: " + ex.Message);
            }
            return View();
        }
        private byte[] ConvertToByteArray(HttpPostedFileBase file)
        {
            if (file != null && file.ContentLength > 0)
            {
                using (var binaryReader = new BinaryReader(file.InputStream))
                {
                    return binaryReader.ReadBytes(file.ContentLength);
                }
            }
            else
            {
                // Log an error if the file is missing
                Console.WriteLine("No file uploaded or file is empty.");
            }
            return null;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> UpdatePartyReportS(CompanyInfo CompanyInfo, HttpPostedFileBase Signimg, HttpPostedFileBase Headerimg, HttpPostedFileBase Footerimg)
        {

            string companyId = "";
            companyId = Session["CompanyId"].ToString();


            byte[] btsignDocument = null;
            byte[] btheaderImageData = null;
            byte[] btfooterImageData = null;

            if (Signimg != null && Signimg.ContentLength > 0)
            {
                btsignDocument = ConvertToByteArray(Signimg);
            }
            else
            {
                // No new file uploaded, use existing image data from the hidden field
                if (!string.IsNullOrEmpty(Request.Form["ExistingSignImage"]))
                {
                    btsignDocument = Convert.FromBase64String(Request.Form["ExistingSignImage"]);
                }
            }

            if (Headerimg != null && Headerimg.ContentLength > 0)
            {
                btheaderImageData = ConvertToByteArray(Headerimg);
            }
            else
            {
                // No new file uploaded, use existing image data from the hidden field
                if (!string.IsNullOrEmpty(Request.Form["ExistingHeaderImage"]))
                {
                    btheaderImageData = Convert.FromBase64String(Request.Form["ExistingHeaderImage"]);
                }
            }


            if (Footerimg != null && Footerimg.ContentLength > 0)
            {
                btfooterImageData = ConvertToByteArray(Footerimg);
            }
            else
            {
                // No new file uploaded, use existing image data from the hidden field
                if (!string.IsNullOrEmpty(Request.Form["ExistingFooterImage"]))
                {
                    btfooterImageData = Convert.FromBase64String(Request.Form["ExistingFooterImage"]);
                }
            }
            //byte[] btsignDocument = ConvertToByteArray(Signimg);
            //byte[] btheaderImageData = ConvertToByteArray(Headerimg);
            //byte[] btfooterImageData = ConvertToByteArray(Footerimg);

            //if (Signimg == null || Headerimg == null || Footerimg == null)
            //{
            //    return Json(new { status = "error", message = "One or more files are missing." });
            //}

            // If any of the byte arrays are null, return an error
            if (btheaderImageData == null || btfooterImageData == null || btsignDocument == null)
            {
                return Json(new { status = "error", message = "One or more files are missing or invalid." });
            }

            bool blresult = true;
            #region Value Validation

            if (string.IsNullOrEmpty(CompanyInfo.C_AUTHSIGNNAME))
            {
                ModelState.AddModelError("C_AUTHSIGNNAME", "*Mandatory");
                blresult = false;
            }

            else if (!Regex.IsMatch(CompanyInfo.C_AUTHSIGNNAME, @"^[a-zA-Z\s\.]*$"))
            {
                ModelState.AddModelError("C_AUTHSIGNNAME", "Name should not contain digits");
                blresult = false;
            }
            if (string.IsNullOrEmpty(CompanyInfo.C_AUTHPOSITION))
            {
                ModelState.AddModelError("C_AUTHPOSITION", "*Mandatory");
                blresult = false;
            }
            else if (!Regex.IsMatch(CompanyInfo.C_AUTHPOSITION, @"^[a-zA-Z\s\.]*$"))
            {
                ModelState.AddModelError("C_AUTHPOSITION", "Name should not contain digits");
                blresult = false;
            }



            #endregion
            if (blresult == true)
            {
                try
                {

                    var MaterialcatPostURL = ConfigurationManager.AppSettings["ReportInfoUpdate"];
                    string AuthKey = ConfigurationManager.AppSettings["AuthKey"];
                    string APIKey = Session["APIKEY"].ToString();

                    var content = $@"{{
                        ""c_RECID"": {companyId},
                        ""c_AUTHSIGNNAME"": ""{CompanyInfo.C_AUTHSIGNNAME}"",
                        ""c_AUTHPOSITION"": ""{CompanyInfo.C_AUTHPOSITION}"",
                        ""c_AUTHORIZESIGNATURE"": ""{(btsignDocument != null ? Convert.ToBase64String(btsignDocument) : Request.Form["ExistingSignImage"])}"",
                        ""c_HEADERIMAGE"":""{(btheaderImageData != null ? Convert.ToBase64String(btheaderImageData) : Request.Form["ExistingHeaderImage"])}"",
                        ""c_FOOTERIMAGE"": ""{(btfooterImageData != null ? Convert.ToBase64String(btfooterImageData) : Request.Form["ExistingFooterImage"])}""
                    }}";

                    var request = new HttpRequestMessage
                    {
                        RequestUri = new Uri(MaterialcatPostURL),
                        Method = HttpMethod.Put,
                        Headers =
                        {
                            {"X-Version", "1" },
                            {HttpRequestHeader.Accept.ToString(), "application/json, application/xml" }
                        },

                        Content = new StringContent(content, System.Text.Encoding.UTF8, "application/json")
                    };

                    var handler = new HttpClientHandler
                    {
                        ServerCertificateCustomValidationCallback = (sender, cert, chain, sslPolicyErrors) => true

                    };
                    var client = new HttpClient(handler)
                    {

                    };
                    client.DefaultRequestHeaders.Add("ApiKey", APIKey);
                    client.DefaultRequestHeaders.Add("Authorization", AuthKey);
                    var response = await client.SendAsync(request);

                    if (response.IsSuccessStatusCode)

                    {

                        string responseBody = await response.Content.ReadAsStringAsync();

                        var apiResponse = JsonConvert.DeserializeObject<ApiResponseInfo>(responseBody);
                        //Session["P_RECID"]= apiResponse.Recid;
                        string message = apiResponse.Message;

                        if (apiResponse.Status == "Y")
                        {
                            return Json(new { status = "success", message = "Company Info Reported updated successfully" });
                        }
                        else if (apiResponse.Status == "U")
                        {
                            return Json(new { status = "error", message = apiResponse.Message });
                        }
                        else if (apiResponse.Status == "N")
                        {
                            return Json(new { status = "error", message = apiResponse.Message });
                        }
                        else
                        {
                            return RedirectToAction("Index", "Companyinfo", new { id = companyId });

                        }
                    }
                    else
                    {
                        ModelState.AddModelError(string.Empty, "Error: " + response.ReasonPhrase);

                    }
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError(string.Empty, "Exception occurred: " + ex.Message);

                }
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> UpdateCompaniesBank(CompanyInfo ObjCompaniesinfo)
        {

            string companyId = "";
            companyId = Session["CompanyId"].ToString();
            var MaterialcatPostURL = ConfigurationManager.AppSettings["UpdateCompaniesBankDetail"];
            string AuthKey = ConfigurationManager.AppSettings["AuthKey"];
            string APIKey = Session["APIKEY"].ToString();

            bool blresult = true;

            #region Value Validation

            if (string.IsNullOrEmpty(ObjCompaniesinfo.C_BANKNAME))
            {
                ModelState.AddModelError("C_BANKNAME", "*Mandatory");
                blresult = false;
            }
            if (string.IsNullOrEmpty(ObjCompaniesinfo.C_BRANCHNAME))
            {
                ModelState.AddModelError("C_BRANCHNAME", "*Mandatory");
                blresult = false;
            }
            if (string.IsNullOrEmpty(ObjCompaniesinfo.C_ACCOUNTNAME))
            {
                ModelState.AddModelError("C_ACCOUNTNAME", "*Mandatory");
                blresult = false;
            }
            if (string.IsNullOrEmpty(ObjCompaniesinfo.C_ACCOUNTNO))
            {
                ModelState.AddModelError("C_ACCOUNTNO", "*Mandatory");
                blresult = false;
            }
            else if (!Regex.IsMatch(ObjCompaniesinfo.C_ACCOUNTNO, @"^\d{10,15}$"))
            {
                ModelState.AddModelError("C_ACCOUNTNO", "Account number must be between 10 and 15 digits.");
                blresult = false;
            }
            if (string.IsNullOrEmpty(ObjCompaniesinfo.C_ACCOUNTTYPE))
            {
                ModelState.AddModelError("C_ACCOUNTTYPE", "*Mandatory");
                blresult = false;
            }
            if (string.IsNullOrEmpty(ObjCompaniesinfo.C_IFSCCODE))
            {
                ModelState.AddModelError("C_IFSCCODE", "*Mandatory");
                blresult = false;
            }

            else if (!Regex.IsMatch(ObjCompaniesinfo.C_IFSCCODE, @"^[A-Z]{4}0[A-Z0-9]{6}$"))
            {
                ModelState.AddModelError("C_IFSCCODE", "IFSC code must start with 4 uppercase letters, followed by '0' and then 6 alphanumeric characters.");
                blresult = false;
            }
            if (string.IsNullOrEmpty(ObjCompaniesinfo.C_BANKLOCATION))
            {
                ModelState.AddModelError("C_BANKLOCATION", "*Mandatory");
                blresult = false;
            }
            if (string.IsNullOrEmpty(ObjCompaniesinfo.C_BANKADDRESS))
            {
                ModelState.AddModelError("C_BANKADDRESS", "*Mandatory");
                blresult = false;
            }

            #endregion
            if (blresult == true)
            {
                try
                {
                    var content = $@"{{
                        ""C_RECID"": {Session["companyId"]},
                        ""c_BANKNAME"": ""{ObjCompaniesinfo.C_BANKNAME}"",
                        ""c_BRANCHNAME"": ""{ObjCompaniesinfo.C_BRANCHNAME}"",
                        ""c_ACCOUNTNAME"": ""{ObjCompaniesinfo.C_ACCOUNTNAME}"",
                        ""c_ACCOUNTNO"": ""{ObjCompaniesinfo.C_ACCOUNTNO}"",
                        ""c_ACCOUNTTYPE"": ""{ObjCompaniesinfo.C_ACCOUNTTYPE}"",
                        ""c_IFSCCODE"": ""{ObjCompaniesinfo.C_IFSCCODE}"",
                        ""c_BANKLOCATION"": ""{ObjCompaniesinfo.C_BANKLOCATION}"",
                        ""c_BANKADDRESS"": ""{ObjCompaniesinfo.C_BANKADDRESS}""
                    }}";

                    var request = new HttpRequestMessage
                    {
                        RequestUri = new Uri(MaterialcatPostURL),
                        Method = HttpMethod.Put,
                        Headers =
                        {
                            {"X-Version", "1" },
                            {HttpRequestHeader.Accept.ToString(), "application/json, application/xml" }
                        },

                        Content = new StringContent(content, System.Text.Encoding.UTF8, "application/json")
                    };

                    var handler = new HttpClientHandler
                    {
                        ServerCertificateCustomValidationCallback = (sender, cert, chain, sslPolicyErrors) => true

                    };
                    var client = new HttpClient(handler)
                    {

                    };
                    client.DefaultRequestHeaders.Add("ApiKey", APIKey);
                    client.DefaultRequestHeaders.Add("Authorization", AuthKey);
                    var response = await client.SendAsync(request);

                    if (response.IsSuccessStatusCode)

                    {

                        string responseBody = await response.Content.ReadAsStringAsync();

                        var apiResponse = JsonConvert.DeserializeObject<ApiResponseInfo>(responseBody);
                        //Session["P_RECID"]= apiResponse.Recid;
                        string message = apiResponse.Message;

                        if (apiResponse.Status == "Y")
                        {
                            return Json(new { status = "success", message = "Bank Updated successfully" });
                        }
                        else if (apiResponse.Status == "U")
                        {
                            return Json(new { status = "error", message = apiResponse.Message });
                        }
                        else if (apiResponse.Status == "N")
                        {
                            return Json(new { status = "error", message = apiResponse.Message });
                        }
                        else
                        {
                            return RedirectToAction("List", "Party", new { id = companyId });

                        }
                    }
                    else
                    {
                        ModelState.AddModelError(string.Empty, "Error: " + response.ReasonPhrase);

                    }
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError(string.Empty, "Exception occurred: " + ex.Message);

                }

            }
            return View();
        }




    }
}