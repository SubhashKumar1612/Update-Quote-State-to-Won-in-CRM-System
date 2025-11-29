using Microsoft.Crm.Sdk.Messages;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;

namespace CustomAsWon
{
    public class Class1 : IPlugin
    {
        public void Execute(IServiceProvider serviceProvider)
        {
            ITracingService tracing = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            IPluginExecutionContext context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
            IOrganizationServiceFactory factory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService service = factory.CreateOrganizationService(context.UserId);

            EntityReference quoteRef = (EntityReference)context.InputParameters["Quote"];
            Guid quoteId = quoteRef.Id;

            tracing.Trace("Quote ID: " + quoteId);

            Entity quote = service.Retrieve("quote", quoteId, new ColumnSet("statecode", "statuscode"));
            int state = quote.GetAttributeValue<OptionSetValue>("statecode").Value;

            tracing.Trace("Current State: " + state);

           
            if (state == 0)  
            {
                tracing.Trace("Quote is in Draft. Activating...");

                var activate = new SetStateRequest
                {
                    EntityMoniker = new EntityReference("quote", quoteId),
                    State = new OptionSetValue(1),      
                    Status = new OptionSetValue(2)      
                };

                service.Execute(activate);
                tracing.Trace("Quote Activated Successfully.");
            }

            
            tracing.Trace("Winning the Quote...");

            
            try
            {
                tracing.Trace("Trying to WIN using SetStateRequest...");

                SetStateRequest setState = new SetStateRequest
                {
                    EntityMoniker = new EntityReference("quote", quoteId),
                    State = new OptionSetValue(2),   
                    Status = new OptionSetValue(4)  
                };

                service.Execute(setState);
                context.OutputParameters["QuoteUpdated"] = true;
                //context.OutputParameters["IsSuccess"] = true;
                //context.OutputParameters["Message"] = "Quote updated successfully";


                tracing.Trace("Quote WON Successfully (SetStateRequest).");
            }
            catch (Exception ex)
            {
                tracing.Trace("WIN ERROR: " + ex.ToString());
                throw;
            }

        }
    }
}
