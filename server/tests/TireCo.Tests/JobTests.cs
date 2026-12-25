using System.Net;
using System.Text.RegularExpressions;
using TireCo.Core.Dtos;
using TireCo.Core.Enums;

namespace TireCo.Tests;

public class JobTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static Task<JobDetail> OpenJob(HttpClient c, string plate = "12-3456") =>
        c.PostJson("/api/jobs", new OpenJobRequest(plate, "Toyota", "Corolla")).Read<JobDetail>();

    [Fact]
    public async Task Job_numbers_are_generated_unique_and_in_the_agreed_format()
    {
        var storekeeper = await factory.ClientAsync(ApiFactory.Storekeeper);
        var first = await OpenJob(storekeeper);
        var second = await OpenJob(storekeeper);

        Assert.Matches(new Regex(@"^JOB-\d{4}-\d{4}$"), first.JobNumber);
        Assert.NotEqual(first.JobNumber, second.JobNumber);
        Assert.Equal(JobStatus.Open, first.Status);
    }

    [Fact]
    public async Task Issuing_a_part_reduces_stock_and_the_total_keeps_the_price_at_issue_time()
    {
        var manager = await factory.ClientAsync(ApiFactory.Manager);
        var product = await manager.NewProduct(quantity: 10, price: 10m);
        var job = await OpenJob(manager);

        var detail = await manager.StockOut(product.ProductId, 2, job.JobId).Read<JobDetail>();
        await manager.PutJson($"/api/products/{product.ProductId}", new UpdateProductRequest(
            product.Code, product.Name, product.CategoryId, product.UnitId, 50m, 5, null)).Read<ProductDetail>();

        Assert.Equal(20m, detail.TotalPartsCost);
        Assert.Equal(20m, (await manager.GetJson<JobDetail>($"/api/jobs/{job.JobId}")).TotalPartsCost);   // price change later does not move it
        Assert.Equal(8, (await manager.GetJson<ProductDetail>($"/api/products/{product.ProductId}")).QuantityOnHand);
    }

    [Fact]
    public async Task Issuing_to_a_closed_job_or_more_than_on_hand_is_refused()
    {
        var manager = await factory.ClientAsync(ApiFactory.Manager);
        var product = await manager.NewProduct(quantity: 2);
        var job = await OpenJob(manager);

        Assert.Equal(HttpStatusCode.BadRequest, (await manager.StockOut(product.ProductId, 3, job.JobId)).StatusCode);

        var closed = await manager.PostAsync($"/api/jobs/{job.JobId}/close", null).Read<JobDetail>();
        Assert.Equal(JobStatus.Closed, closed.Status);
        Assert.Equal(HttpStatusCode.BadRequest, (await manager.StockOut(product.ProductId, 1, job.JobId)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await manager.PostAsync($"/api/jobs/{job.JobId}/close", null)).StatusCode);
        Assert.Equal(2, (await manager.GetJson<ProductDetail>($"/api/products/{product.ProductId}")).QuantityOnHand);
    }

    [Fact]
    public async Task Job_search_and_status_filter_and_admin_is_refused()
    {
        var storekeeper = await factory.ClientAsync(ApiFactory.Storekeeper);
        var job = await OpenJob(storekeeper, "ZZ-9999");

        var found = await storekeeper.GetJson<JobListItem[]>("/api/jobs?search=ZZ-9999&status=Open");
        Assert.Equal(job.JobId, Assert.Single(found).JobId);
        Assert.Empty(await storekeeper.GetJson<JobListItem[]>("/api/jobs?search=ZZ-9999&status=Closed"));
        Assert.Equal(HttpStatusCode.Forbidden, (await (await factory.ClientAsync(ApiFactory.Admin)).GetAsync("/api/jobs")).StatusCode);
    }

    [Fact]
    public async Task Jobs_opened_at_the_same_moment_succeed_or_are_asked_to_try_again()
    {
        var storekeeper = await factory.ClientAsync(ApiFactory.Storekeeper);
        var responses = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ =>
            storekeeper.PostJson("/api/jobs", new OpenJobRequest("11-1111", "Kia", "Rio"))));

        Assert.All(responses, r => Assert.Contains(r.StatusCode, new[] { HttpStatusCode.OK, HttpStatusCode.Conflict }));
        Assert.Contains(responses, r => r.StatusCode == HttpStatusCode.OK);
    }
}
