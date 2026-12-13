using System.Security.Claims;
using System.Text.Json;
using Dhole.Dynamics.Contracts;
using Microsoft.AspNetCore.RateLimiting;

namespace Dhole.Dynamics.Api;

/// <summary>Admin-only immutable revisions; strictly M2M-only execution. No generic OData proxy.</summary>
public static class TemplateEndpoints
{
    public static IEndpointRouteBuilder MapTemplateEndpoints(this IEndpointRouteBuilder app)
    {
        var admin=app.MapGroup("/api/admin/v1/connections/{code}")
            .WithGroupName("admin-v1")
            .RequireRateLimiting("AdminRate").RequireCsrfForWrites();
        admin.MapGet("/templates",List).RequireAuthorization("dhole.dynamics.templates.view");
        admin.MapGet("/templates/{name}",Detail).RequireAuthorization("dhole.dynamics.templates.view-detail");
        admin.MapPost("/templates/{name}/versions",Create).RequireAuthorization("dhole.dynamics.templates.create-version");
        admin.MapPost("/templates/{name}/versions/{version:int}/preview",Preview).RequireAuthorization("dhole.dynamics.templates.preview-version");
        admin.MapPut("/templates/{name}/active",Activate).RequireAuthorization("dhole.dynamics.templates.activate");
        admin.MapGet("/templates/{name}/export",Export).RequireAuthorization("dhole.dynamics.templates.export");
        admin.MapPost("/templates/import",Import).RequireAuthorization("dhole.dynamics.templates.import");
        admin.MapGet("/references/{space}/{entity}/{internalId}",GetReference).RequireAuthorization("dhole.dynamics.references.view");

        var security=app.MapGroup("/api/admin/v1/connections/{code}")
            .WithGroupName("admin-v1")
            .RequireRateLimiting("AdminRate").RequireCsrfForWrites();
        security.MapPut("/references",SetReference).RequireAuthorization("dhole.dynamics.references.upsert");
        security.MapGet("/allowed-actions",ListActions).RequireAuthorization("dhole.dynamics.allowed-actions.view");
        security.MapPost("/allowed-actions",SaveAction).RequireAuthorization("dhole.dynamics.allowed-actions.upsert");
        security.MapPut("/allowed-actions/{entity}/{name}/enabled",EnableAction).RequireAuthorization("dhole.dynamics.allowed-actions.set-enabled");

        app.MapPost("/api/v1/templates/{name}/execute",Execute)
            .WithGroupName("v1").RequireAuthorization("M2M").RequireAuthorization("dhole.dynamics.m2m.templates.execute");
        return app;
    }

    private static async Task<IResult> List(string code,ReadAccessRepository access,
        TemplateRepository repo,HttpContext http,CancellationToken ct) =>
        await Guard(http,async()=>{
            var conn=await access.ConnectionAsync(code,ct);
            return Results.Ok(await repo.ListAsync(conn.Id,ct));
        });

    private static async Task<IResult> Detail(string code,string name,ReadAccessRepository access,
        TemplateRepository repo,HttpContext http,CancellationToken ct) =>
        await Guard(http,async()=>{
            var conn=await access.ConnectionAsync(code,ct);
            return await repo.FindAsync(conn.Id,name,ct) is { } item
                ? Results.Ok(item) : ApiProblems.Create(http,404,"template_missing","Template not found.");
        });

    private static async Task<IResult> Create(string code,string name,IntegrationTemplate definition,
        TemplateOrchestrator engine,ClaimsPrincipal user,HttpContext http,CancellationToken ct) =>
        await Guard(http,async()=>Results.Ok(await engine.CreateDraftAsync(code,name,definition,
            ScopeSecurity.ActorId(user),ct)));

    private static async Task<IResult> Activate(string code,string name,TemplateActivation request,
        TemplateOrchestrator engine,ClaimsPrincipal user,HttpContext http,CancellationToken ct) =>
        await Guard(http,async()=>Results.Ok(await engine.ActivateAsync(code,name,request.Version,
            ScopeSecurity.ActorId(user),ct)));

    private static async Task<IResult> Preview(string code,string name,int version,
        IReadOnlyDictionary<string,JsonElement> body,TemplateOrchestrator engine,
        ClaimsPrincipal actor,HttpContext http,CancellationToken ct) =>
        await Guard(http,async()=>Results.Ok(await engine.PreviewAsync(code,name,version,body,ct,actor)));

    private static async Task<IResult> Export(string code,string name,int version,
        ReadAccessRepository access,TemplateRepository repo,HttpContext http,CancellationToken ct) =>
        await Guard(http,async()=>{
            var conn=await access.ConnectionAsync(code,ct);
            var template=await repo.FindAsync(conn.Id,name,ct)
                ?? throw new ReadRejected(404,"template_missing");
            var selected=template.History.SingleOrDefault(r=>r.Version==version)
                ?? throw new ReadRejected(404,"template_version_missing");
            // Only configuration - NEVER includes connection secrets, identities or stored reference GUIDs.
            return Results.Ok(new TemplateExport("dhole.template.v1",name,selected.Definition));
        });

    private static async Task<IResult> Import(string code,TemplateExport input,
        TemplateOrchestrator engine,ClaimsPrincipal actor,HttpContext http,CancellationToken ct) =>
        await Guard(http,async()=>{
            if(input.Format!="dhole.template.v1" || input.Definition is null)
                throw new ReadRejected(400,"unsupported_template_export");
            // Validation, brand new immutable revision, AND remains disabled until separately activated.
            return Results.Ok(await engine.CreateDraftAsync(code,input.Name,input.Definition,
                ScopeSecurity.ActorId(actor),ct));
        });

    private static async Task<IResult> SetReference(string code,ReferenceWrite input,
        ExternalReferenceRepository repository,ReadAccessRepository access,ClaimsPrincipal actor,
        HttpContext http,CancellationToken ct) =>
        await Guard(http,async()=>{
            var connection=await access.ConnectionAsync(code,ct);
            return Results.Ok(await repository.UpsertAsync(connection.Id,input,
                ScopeSecurity.ActorId(actor),ct));
        });

    private static async Task<IResult> GetReference(string code,string space,string entity,
        string internalId,ExternalReferenceRepository repository,ReadAccessRepository access,
        HttpContext http,CancellationToken ct) =>
        await Guard(http,async()=>{
            var connection=await access.ConnectionAsync(code,ct);
            var result=await repository.FindAsync(connection.Id,space,internalId,entity,ct);
            return result is not null?Results.Ok(result):
                ApiProblems.Create(http,404,"reference_missing","Reference not found.");
        });

    private static async Task<IResult> ListActions(string code,
        ActionPolicyRepository repo,ReadAccessRepository access,HttpContext http,CancellationToken ct) =>
        await Guard(http,async()=>{
            var conn=await access.ConnectionAsync(code,ct);
            return Results.Ok(await repo.ListAsync(conn.Id,ct));
        });

    private static async Task<IResult> SaveAction(string code,BoundActionWrite definition,
        ActionPolicyRepository repo,WriteAccessService access,ClaimsPrincipal actor,
        HttpContext http,CancellationToken ct) =>
        await Guard(http,async()=>{
            var policy=await access.ResolveAsync(code,definition.EntityName,ct);
            return Results.Ok(await repo.SetAsync(policy.Connection.Id,definition,
                ScopeSecurity.ActorId(actor),ct));
        });

    private static async Task<IResult> EnableAction(string code,string entity,string name,
        MetadataToggle toggle,ActionPolicyRepository repo,WriteAccessService access,
        ClaimsPrincipal actor,HttpContext http,CancellationToken ct) =>
        await Guard(http,async()=>{
            var policy=await access.ResolveAsync(code,entity,ct);
            return Results.Ok(await repo.EnableAsync(policy.Connection.Id,entity,name,
                toggle.Enabled,ScopeSecurity.ActorId(actor),ct));
        });

    private static async Task<IResult> Execute(string name,TemplateInputs request,
        TemplateOrchestrator engine,ClaimsPrincipal actor,HttpContext http,CancellationToken ct) =>
        await Guard(http,async()=>{
            var result=await engine.ExecuteAsync(actor,name,request,
                http.Request.Headers["Idempotency-Key"].ToString(),ct);
            return result is WriteResult write
                ? Results.Json(write,statusCode:write.State=="ambiguous"?409:
                    write.State=="rejected"?write.HttpStatus??502:200)
                : Results.Ok(result);
        });

    private static async Task<IResult> Guard(HttpContext http,Func<Task<IResult>> execute)
    {
        try{return await execute();}
        catch(ReadRejected e){return ApiProblems.Create(http,e.Status,e.Code,"Template request rejected.");}
        catch(UnauthorizedAccessException){return ApiProblems.Create(http,403,"template_denied","Template field denied.");}
        catch(ArgumentException){return ApiProblems.Create(http,400,"invalid_template","Invalid template definition.");}
        catch(HttpRequestException){return ApiProblems.Create(http,502,"dataverse_unavailable","Dataverse is unavailable.");}
        catch(TaskCanceledException){return ApiProblems.Create(http,504,"dataverse_timeout","Dataverse request timed out.");}
        catch(Microsoft.Identity.Client.MsalException)
        {return ApiProblems.Create(http,502,"dataverse_identity","Dataverse identity unavailable.");}
    }
}
