using System.Text;
using LibreDevOps.Ldo.Core.Http;

namespace LibreDevOps.Ldo.Core.Tests.Http;

[TestClass]
public sealed class ApiErrorsTests
{
    [TestMethod]
    [DataRow("""{"errorCode":"PermissionScopeNotGranted","message":"missing scope RoleX"}""", "PermissionScopeNotGranted: missing scope RoleX")]
    [DataRow("""{"ErrorCode":"Forbidden","Message":"{\"code\":\"Inner\",\"message\":\"An error has\\n   occurred\"}"}""", "Forbidden: Inner: An error has occurred")]
    [DataRow("  plain words\r\n over   lines ", "plain words over lines")]
    [DataRow("{not json", "{not json")]
    [DataRow("""{"message": 5}""", "")]
    [DataRow("""[1]""", "[1]")]
    [DataRow(null, "")]
    public void A_message_becomes_one_readable_line(string? message, string readable) =>
        Assert.AreEqual(readable, ApiErrors.Readable(message));

    [TestMethod]
    public void A_long_message_is_cut_to_four_hundred_characters()
    {
        string readable = ApiErrors.Readable(new string('x', 5000));

        Assert.HasCount(400, readable);
        Assert.EndsWith("...", readable);
    }

    [TestMethod]
    public void Kusto_errors_are_read_from_the_deepest_one_with_where_in_the_query_it_is()
    {
        ApiErrors.Fields fields = ApiErrors.Read(Encoding.UTF8.GetBytes("""
            {"error": {"code": "BadArgumentError", "message": "The request had some invalid properties",
              "innererror": {"code": "SyntaxError", "message": "A recognition error occurred.",
                "innererror": {"code": "SYN0002", "message": "Query could not be parsed", "@message": "Query could not be parsed at '|' [line:position=2:4]"}}}}
            """));

        Assert.AreEqual("SYN0002", fields.Code);
        Assert.AreEqual("Query could not be parsed (line 2, position 4)", fields.Message);
        Assert.IsNull(fields.RequestId);
    }

    [TestMethod]
    public void Key_vaults_inner_code_comes_with_the_first_line_of_its_outer_message_not_who_asked()
    {
        ApiErrors.Fields fields = ApiErrors.Read(Encoding.UTF8.GetBytes("""
            {"error": {"code": "Forbidden", "message": "Caller is not authorized to perform action on resource.\r\nCaller: appid=00000000-0000-0000-0000-000000000000\r\nVault: kv-app;location=uksouth\r\n",
              "innererror": {"code": "ForbiddenByRbac"}}}
            """));

        Assert.AreEqual(("ForbiddenByRbac", "Caller is not authorized to perform action on resource."), (fields.Code, fields.Message));
    }

    [TestMethod]
    public void The_sign_in_services_shape_gives_its_code_and_the_first_line_of_its_description()
    {
        ApiErrors.Fields fields = ApiErrors.Read(Encoding.UTF8.GetBytes("""{"error": "invalid_grant", "error_description": "AADSTS50173: The grant has expired.\r\nTrace ID: 1"}"""));

        Assert.AreEqual("invalid_grant", fields.Code);
        Assert.AreEqual("AADSTS50173: The grant has expired.", fields.Message);
    }

    [TestMethod]
    public void Atlassians_shape_gives_its_messages_and_each_fields_problem_and_no_code()
    {
        ApiErrors.Fields fields = ApiErrors.Read(Encoding.UTF8.GetBytes("""
            {"errorMessages":["Issue does not exist or you do not have permission to see it. ", 4],"errors":{"comment":"Comment body can not be empty!","n":1}}
            """));

        Assert.AreEqual((null, "Issue does not exist or you do not have permission to see it.; comment: Comment body can not be empty!"), (fields.Code, fields.Message));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("""{"errorMessages":[""],"errors":{}}""")]
    [DataRow("not json")]
    [DataRow("[]")]
    [DataRow("""{"errorMessages": []}""")]
    [DataRow("""{"error": 5}""")]
    public void A_body_that_says_nothing_gives_nothing(string body) =>
        Assert.AreSame(ApiErrors.Fields.None, ApiErrors.Read(Encoding.UTF8.GetBytes(body)));
}
