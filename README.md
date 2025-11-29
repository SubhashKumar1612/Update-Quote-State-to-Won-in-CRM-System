

# QuoteToWon: Button → JS Web Resource → Custom Action → Plugin → UI Refresh

This README describes the complete, step-by-step flow you implemented: creating a ribbon/button that calls a JavaScript web resource which invokes a Custom Action. The Custom Action triggers a server plugin that updates the Quote record. The plugin returns an output parameter which the Custom Action exposes. The web resource reads that output and refreshes the UI.

---

## 1. Goal

When the user clicks the custom button on a Quote form, the system should:

1. Execute a JavaScript web resource.
2. Call a Custom Action (which triggers a server-side plugin).
3. Plugin finds and updates the target Quote record.
4. Plugin sets an output parameter (e.g. `QuoteUpdated = true`).
5. The web resource reads the output parameter and refreshes the form UI and shows a notification.

---

## 2. Prerequisites

* Access to Power Apps / Dynamics 365 solution where the Quote entity is present.
* Solution customization rights (to add Web Resources, Actions, Buttons, and register plugins).
* Plugin registered via Plugin Registration Tool (or other deployment method).
* Knowledge of where to add ribbon/button (Ribbon Workbench or Command Bar Designer).

---

## 3. High-level Steps (overview)

1. Create the Custom Action (Process → Action) with input parameter(s) and **an output parameter** (e.g. `QuoteUpdated` boolean or string).
2. Implement & register a Plugin that executes for the Action — plugin fetches and updates the Quote record, then sets the output parameter value.
3. Add a JavaScript web resource that calls the Custom Action using `Xrm.WebApi.online.execute()` (or `Xrm.Utility.invokeProcessAction()`), reads the output parameter, and refreshes the form.
4. Create a custom button on the Quote form command bar that calls the JavaScript web resource function.
5. Test and validate the end-to-end flow.

---

## 4. Create the Custom Action (detailed)

1. In your solution: click **New → Process → Action**.
2. Set the primary entity if needed (optional). Give it a meaningful name, e.g. `crd81_QuoteToWon`.
3. Add **Input Parameters** if you want to pass data. Example: `QuoteId` (String or EntityReference pattern).
4. **Important:** Add an **Output Parameter** that will indicate plugin success. Example:

   * Name: `QuoteUpdated`
   * Type: `Boolean` (or `String`)
5. Save and Activate the Action.

*NOTE:* The output parameter is the key piece that allows the client side to get a response and then refresh the UI.

---

## 5. Implement the Plugin (C#) — outline

1. Create a plugin class that implements `IPlugin` and handles the Action operation name.
2. Read the input (if provided) or find the Quote Id from the context.
3. Retrieve the quote record, perform the update (set state, status, or fields), and call `service.Update(entity)`.
4. Set the output parameter on the `context.OutputParameters` (or within the `execute` response) so the action returns it to the client.

Example snippet (conceptual):

```csharp
public void Execute(IServiceProvider serviceProvider)
{
    IPluginExecutionContext context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
    IOrganizationServiceFactory factory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
    IOrganizationService service = factory.CreateOrganizationService(context.UserId);

    // Read Quote reference from InputParameters or context
    // var quoteRef = (EntityReference)context.InputParameters["Quote"]; // if passed

    // Fetch and update record
    // var quote = service.Retrieve("quote", quoteGuid, new ColumnSet(true));
    // quote["statuscode"] = new OptionSetValue(3); // example
    // service.Update(quote);

    // Return output param
    context.OutputParameters["QuoteUpdated"] = true;
}
```

Note: exact plugin logic depends on your business rules.

---

## 6. JavaScript Web Resource — calling the Action and reading the output

Place the following JavaScript in a web resource (script file) and expose the function for the button to call. The script below is a refined version of your `callWinQuoteAction` with inline comments.

```js
function callWinQuoteAction(primaryControl) {
    var formContext = primaryControl;
    var quoteId = formContext.data.entity.getId().replace("{", "").replace("}", "");

    // Build the request for the Custom Action
    var req = {
        Quote: { id: quoteId, entityType: "quote" },
        getMetadata: function () {
            return {
                boundParameter: null,
                operationType: 0,
                operationName: "crd81_QuoteToWon",
                parameterTypes: {
                    Quote: { typeName: "mscrm.quote", structuralProperty: 5 }
                }
            };
        }
    };

    Xrm.WebApi.online.execute(req).then(
        function success(result) {
            if (result.ok) {
                result.json().then(function (response) {
                    console.log("Custom Action Response:", response);

                    // Read the output parameter - name must match Action output
                    var isSuccess = response.QuoteUpdated;

                    if (isSuccess === true) {
                        Xrm.App.addGlobalNotification({ type: 2, level: 3, message: "Quote set to Won successfully!" }).then(console.log);

                        // Refresh the current form data
                        formContext.data.refresh();
                    } else {
                        Xrm.App.addGlobalNotification({ type: 1, level: 3, message: "Quote update failed." });
                    }
                });
            }
        },
        function (error) {
            Xrm.App.addGlobalNotification({ type: 1, level: 3, message: "Error: " + error.message });
        }
    );
}
```

**Important details:**

* The `operationName` must exactly match the Action name in Dataverse.
* The output parameter key `QuoteUpdated` must match what your plugin writes.
* `formContext.data.refresh()` triggers the UI refresh. You may use `formContext.data.refresh(true)` for force refresh.

---

## 7. Add the Web Resource to the Solution & Attach to Button

1. In Solution Explorer, add the JavaScript file as a **Web Resource** (`.js`).
2. Publish the customization.
3. Use **Ribbon Workbench** or the modern Command Bar designer to add a new button to the Quote form command bar.
4. Configure the Command for the button to **call a JavaScript action** and specify the web resource and function name: `callWinQuoteAction`.
5. Pass `PrimaryControl` (first parameter) from the command definition so your function receives `primaryControl`.
6. Publish changes.

---

## 8. Register the Plugin for the Custom Action

1. Register the plugin step for the **action** message (e.g. `crd81_QuoteToWon`) and make sure it is set to run in the appropriate pipeline stage (usually **PostOperation**).
2. Ensure secure configuration and user impersonation settings are correct.
3. Test plugin in isolation (use Plugin Registration Tool trace logging or debugging) to make sure it runs and sets the `QuoteUpdated` output parameter.

---

## 9. How the UI Refresh Works (why output param matters)

* When a client calls a Custom Action via `Xrm.WebApi.execute`, the client receives a JSON response only if the Action returns an output parameter.
* Without an output, the response may not contain a payload your client can rely upon, and some UI frameworks might not assume a change occurred.
* Returning a boolean `QuoteUpdated = true` guarantees the client receives a clear success flag; your JS can then explicitly call `formContext.data.refresh()` to update the UI.

---

## 10. Testing Steps

1. Publish all customizations.
2. Open a Quote record.
3. Click the custom button.
4. Observe notifications and verify Quote fields / status changed.
5. Confirm the UI refreshed (fields, grids or subgrids show updated values).
6. Check browser console for `Custom Action Response:` logs to verify response payload.
7. If failing, inspect plugin registration logs/tracing and server-side exceptions.

---

## 11. Troubleshooting

* **No response in console**: Ensure the Action returns output and the `operationName` is correct.
* **Push fails or plugin not executing**: Verify plugin step is registered for the Action name and correct stage.
* **UI still not refreshing**: Use `formContext.data.refresh(true)` and consider reloading the page as a last resort.

---

## 12. Commit Message Suggestions

Here are short commit messages you can use when committing these changes:

```
fix: add custom action + plugin flow to update quote and refresh UI
```

or

```
UI refresh fix: return output parameter from custom action
```

---

## 13. Web Resource (attach) — JavaScript

The web resource code (paste this as the web resource at the end of this README):

```js
// Web Resource: crd81_QuoteToWon.js
function callWinQuoteAction(primaryControl) {
    var formContext = primaryControl;
    var quoteId = formContext.data.entity.getId().replace("{", "").replace("}", "");

    var req = {
        Quote: { id: quoteId, entityType: "quote" },
        getMetadata: function () {
            return {
                boundParameter: null,
                operationType: 0,
                operationName: "crd81_QuoteToWon",
                parameterTypes: {
                    Quote: { typeName: "mscrm.quote", structuralProperty: 5 }
                }
            };
        }
    };

    Xrm.WebApi.online.execute(req).then(
        function success(result) {
            if (result.ok) {
                result.json().then(function (response) {
                    console.log("Custom Action Response:", response);
                    var isSuccess = response.QuoteUpdated;

                    if (isSuccess === true) {
                        Xrm.App.addGlobalNotification({ type: 2, level: 3, message: "Quote set to Won successfully!" }).then(console.log);
                        formContext.data.refresh();
                    } else {
                        Xrm.App.addGlobalNotification({ type: 1, level: 3, message: "Quote update failed." });
                    }
                });
            }
        },
        function (error) {
            Xrm.App.addGlobalNotification({ type: 1, level: 3, message: "Error: " + error.message });
        }
    );
}
```

---

## 14. Final Notes

* Keep the Action name, input/output names, and JS keys strictly consistent. Minor typos cause silent failures.
* Use browser console logs to debug the payload from the Action.
* If the plugin performs heavy logic, consider making it async-safe and handling failures gracefully.

 Author :Subhash Kumar
