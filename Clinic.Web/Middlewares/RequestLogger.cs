


using System.Text;



namespace Clinic.Web.Middlewares;

public class RequestLogger
{
    private readonly RequestDelegate _next;
    private readonly IServiceProvider _serviceProvider;

    public RequestLogger(RequestDelegate next,
                                    IServiceProvider serviceProvider)
    {
        _next = next;
        _serviceProvider = serviceProvider;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Log request method and headers
        var request = context.Request;
        var requestId = Guid.NewGuid().ToString();
        context.Items["RequestId"] = requestId;

        var requestLog = new RequestLog
        {
            Method = request.Method,
            URL = $"{request.Path.Value}",
            RequestGuid = requestId,
            Time = DateTime.Now,
        };

        // prepare headers
        StringBuilder headers = new StringBuilder();
        foreach (var header in request.Headers)
        {
            headers.AppendLine($"{header.Key}: {header.Value}");
        }

        requestLog.Headers = headers.ToString();

        requestLog.Querystring = request.QueryString.Value;

        if (context.Request.Method.ToLower() != "get")
        {
            // prepare body
            context.Request.EnableBuffering();
            using (var reader = new StreamReader(context.Request.Body, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true))
            {
                requestLog.Body = await reader.ReadToEndAsync();
                context.Request.Body.Position = 0; // Reset the request body stream position so the next middleware can read it
            }
        }

        using (var scope = _serviceProvider.CreateScope())
        {
            var dbContext = (ApplicationDbContext)scope.ServiceProvider.GetService(typeof(ApplicationDbContext));

            dbContext.RequestLogs.Add(requestLog);
            dbContext.SaveChanges();
        }

        // Call the next middleware in the pipeline
        await _next(context);
    }
}
