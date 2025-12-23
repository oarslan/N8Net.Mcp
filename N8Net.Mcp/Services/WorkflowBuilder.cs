using N8Net.Mcp.Models;
using N8Net.Mcp.Exceptions;
using System.Text;

namespace N8Net.Mcp.Services;

public class WorkflowBuilder : IWorkflowBuilder
{
    private static readonly Dictionary<string, string> NodeNameMap = new(StringComparer.OrdinalIgnoreCase)
    {
        { "http", "HTTP Request" },
        { "httprequest", "HTTP Request" },
        { "webhook", "Webhook" },
        { "set", "Set" },
        { "code", "Code" },
        { "function", "Function" },
        { "postgres", "Postgres" },
        { "postgre", "Postgres" },
        { "postgresql", "Postgres" },
        { "mysql", "MySQL" },
        { "slack", "Slack" },
        { "smtp", "SMTP Email" },
        { "gmail", "Gmail" },
        { "kafka", "Kafka" },
        { "redis", "Redis" },
        { "schedule", "Schedule Trigger" },
        { "cron", "Schedule Trigger" },
        { "manual", "Manual Trigger" },
        { "github", "GitHub Trigger" },
        { "discord", "Discord Trigger" },
        { "telegram", "Telegram Trigger" }
    };

    public N8nWorkflow BuildWorkflow(string workflowName, string description, string triggerType, string nodes)
    {
        ValidateWorkflowInputs(workflowName, description, triggerType);

        var workflow = new N8nWorkflow
        {
            Name = workflowName
        };

        var triggerId = Guid.NewGuid().ToString();
        var (triggerNode, _) = GenerateTriggerNode(triggerId, triggerType, workflowName);
        workflow.Nodes.Add(triggerNode);

        var (allNodes, branchInfo) = ParseNodesWithBranches(nodes);
        workflow.Nodes.AddRange(allNodes);

        workflow.Connections = BuildConnectionsWithBranches(triggerNode, allNodes, branchInfo);

        return workflow;
    }

    private static void ValidateWorkflowInputs(string workflowName, string description, string triggerType)
    {
        if (string.IsNullOrWhiteSpace(workflowName))
        {
            throw new WorkflowValidationException(
                "Workflow name cannot be empty",
                workflowName ?? "",
                "BuildWorkflow");
        }

        if (workflowName.Length > 200)
        {
            throw new WorkflowValidationException(
                $"Workflow name is too long ({workflowName.Length} characters). Maximum allowed is 200 characters.",
                workflowName,
                "BuildWorkflow");
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new WorkflowValidationException(
                "Workflow description cannot be empty",
                description ?? "",
                "BuildWorkflow");
        }

        if (string.IsNullOrWhiteSpace(triggerType))
        {
            throw new WorkflowValidationException(
                "Trigger type cannot be empty",
                triggerType ?? "",
                "BuildWorkflow");
        }
    }

    private (List<N8nNode> nodes, Dictionary<string, (List<N8nNode> trueBranch, List<N8nNode> falseBranch)> branchInfo) ParseNodesWithBranches(string nodes)
    {
        var allNodes = new List<N8nNode>();
        var branchInfo = new Dictionary<string, (List<N8nNode>, List<N8nNode>)>();

        if (string.IsNullOrWhiteSpace(nodes)) return (allNodes, branchInfo);

        var nodeSpecs = SplitNodesRespectingParentheses(nodes);
        int nodeCounter = 0;

        for (int i = 0; i < nodeSpecs.Count; i++)
        {
            var trimmedSpec = nodeSpecs[i].Trim();

            if (trimmedSpec.StartsWith('(') && trimmedSpec.EndsWith(')'))
            {
                continue;
            }

            if (trimmedSpec.StartsWith("if[", StringComparison.OrdinalIgnoreCase))
            {
                var ifNode = ParseDetailedIfNode(trimmedSpec, nodeCounter);
                allNodes.Add(ifNode);
                // Increment counter for the IF node itself - branches will increment separately
                nodeCounter++;

                if (i + 1 < nodeSpecs.Count && nodeSpecs[i + 1].Trim().StartsWith('(') &&
                    i + 2 < nodeSpecs.Count && nodeSpecs[i + 2].Trim().StartsWith('('))
                {
                    var trueBranchContent = nodeSpecs[i + 1].Trim().Trim('(', ')');
                    var trueBranchNodes = ParseBranchNodes(trueBranchContent, ref nodeCounter);
                    allNodes.AddRange(trueBranchNodes);

                    var falseBranchContent = nodeSpecs[i + 2].Trim().Trim('(', ')');
                    var falseBranchNodes = ParseBranchNodes(falseBranchContent, ref nodeCounter);
                    allNodes.AddRange(falseBranchNodes);

                    branchInfo[ifNode.Name] = (trueBranchNodes, falseBranchNodes);
                }

                continue;
            }

            if (trimmedSpec.StartsWith("http[", StringComparison.OrdinalIgnoreCase))
            {
                var node = ParseDetailedHttpNode(trimmedSpec, nodeCounter);
                allNodes.Add(node);
                nodeCounter++;
                continue;
            }

            var simpleNode = GenerateNode(trimmedSpec, nodeCounter);
            allNodes.Add(simpleNode);
            nodeCounter++;
        }

        return (allNodes, branchInfo);
    }

    private List<N8nNode> ParseBranchNodes(string branchContent, ref int nodeCounter)
    {
        var branchNodes = new List<N8nNode>();
        var specs = branchContent.Split(',', StringSplitOptions.RemoveEmptyEntries);

        foreach (var spec in specs)
        {
            var trimmedSpec = spec.Trim();

            if (trimmedSpec.StartsWith("http[", StringComparison.OrdinalIgnoreCase))
            {
                branchNodes.Add(ParseDetailedHttpNode(trimmedSpec, nodeCounter));
            }
            else if (trimmedSpec.StartsWith("if[", StringComparison.OrdinalIgnoreCase))
            {
                branchNodes.Add(ParseDetailedIfNode(trimmedSpec, nodeCounter));
            }
            else
            {
                branchNodes.Add(GenerateNode(trimmedSpec, nodeCounter));
            }

            nodeCounter++;  // Increment after using current value
        }

        return branchNodes;
    }

    private string ResolveDisplayName(string rawType)
    {
        var key = rawType.ToLower();
        if (NodeNameMap.TryGetValue(key, out var mapped))
            return mapped;

        return char.ToUpper(key[0]) + key.Substring(1);
    }

    private double[] CalculateNodePosition(int index)
    {
        const int nodesPerRow = 3;
        const double xStart = 450;
        const double yStart = 300;
        const double xGap = 220;
        const double yGap = 180;

        int row = index / nodesPerRow;
        int col = index % nodesPerRow;

        double x = xStart + (col * xGap);
        double y = yStart + (row * yGap);

        return new[] { x, y };
    }

    private static List<string> SplitNodesRespectingParentheses(string nodes)
    {
        var result = new List<string>();
        var current = new StringBuilder();
        int parenthesesDepth = 0;
        int squareBracketDepth = 0;
        int curlyBracketDepth = 0;

        for (int i = 0; i < nodes.Length; i++)
        {
            char c = nodes[i];

            if (c == '(')
            {
                parenthesesDepth++;
                current.Append(c);
            }
            else if (c == ')')
            {
                parenthesesDepth--;
                current.Append(c);
            }
            else if (c == '[')
            {
                squareBracketDepth++;
                current.Append(c);
            }
            else if (c == ']')
            {
                squareBracketDepth--;
                current.Append(c);
            }
            else if (c == '{')
            {
                curlyBracketDepth++;
                current.Append(c);
            }
            else if (c == '}')
            {
                curlyBracketDepth--;
                current.Append(c);
            }
            else if (c == ',' && parenthesesDepth == 0 && squareBracketDepth == 0 && curlyBracketDepth == 0)
            {
                if (current.Length > 0)
                {
                    result.Add(current.ToString());
                    current.Clear();
                }
            }
            else
            {
                current.Append(c);
            }
        }

        if (current.Length > 0)
        {
            result.Add(current.ToString());
        }

        return result;
    }

    private N8nNode ParseDetailedHttpNode(string spec, int index)
    {
        try
        {
            var content = ParseRawHttpSpec(spec);

            if (string.IsNullOrWhiteSpace(content))
            {
                throw new NodeParsingException(
                    "HTTP node specification is empty or malformed. Expected format: 'http[METHOD:url|options]'",
                    spec,
                    index);
            }

            var parts = SplitHttpSpec(content);

            if (parts.Count == 0 || string.IsNullOrWhiteSpace(parts[0]))
            {
                throw new NodeParsingException(
                    "HTTP node must specify a URL. Expected format: 'http[METHOD:url|options]'",
                    spec,
                    index);
            }

            var (method, initialUrl) = ParseMethodAndUrl(parts[0]);

            if (string.IsNullOrWhiteSpace(initialUrl))
            {
                throw new NodeParsingException(
                    "HTTP node URL cannot be empty",
                    spec,
                    index);
            }

            if (!Uri.TryCreate(initialUrl.Split('?')[0], UriKind.Absolute, out _))
            {
                throw new NodeParsingException(
                    $"Invalid URL format: '{initialUrl}'. URL must be absolute (e.g., http://example.com or https://example.com)",
                    spec,
                    index);
            }

            var (url, queryParams) = ParseQueryParameters(initialUrl);

            var (headers, bodyParams, jsonBody, timeout) = ParseHttpOptions(parts);


            var parameters = BuildHttpNodeParameters(url, method, queryParams, headers, bodyParams, jsonBody, timeout);

            var nodeId = Guid.NewGuid().ToString();
            var nodeName = $"HTTPRequest{index + 1}";
            var position = CalculateNodePosition(index);

            return new N8nNode
            {
                Id = nodeId,
                Name = nodeName,
                Type = "n8n-nodes-base.httpRequest",
                Parameters = parameters,
                Position = position
            };
        }
        catch (NodeParsingException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new NodeParsingException(
                $"Failed to parse HTTP node specification: {ex.Message}",
                spec,
                index);
        }
    }

    private string ParseRawHttpSpec(string spec)
    {
        // Format: http[GET:https://x.com?a=name&b=surname|header:s-name=value]
        // Need to find matching bracket, respecting both [] and {} nesting
        var startBracket = spec.IndexOf('[');
        if (startBracket == -1) return string.Empty;

        int squareBracketDepth = 0;
        int curlyBracketDepth = 0;
        int endBracket = -1;

        for (int i = startBracket; i < spec.Length; i++)
        {
            if (spec[i] == '[') squareBracketDepth++;
            else if (spec[i] == '{') curlyBracketDepth++;
            else if (spec[i] == '}') curlyBracketDepth--;
            else if (spec[i] == ']')
            {
                squareBracketDepth--;
                // Only end when we're back to zero square brackets AND zero curly brackets
                if (squareBracketDepth == 0 && curlyBracketDepth == 0)
                {
                    endBracket = i;
                    break;
                }
            }
        }

        if (endBracket == -1) return string.Empty;
        return spec.Substring(startBracket + 1, endBracket - startBracket - 1);
    }

    private List<string> SplitHttpSpec(string content)
    {
        // Split by | but respect { } brackets for JSON bodies
        var parts = new List<string>();
        var current = new StringBuilder();
        int bracketDepth = 0;

        for (int i = 0; i < content.Length; i++)
        {
            char c = content[i];

            if (c == '{' || c == '[')
            {
                bracketDepth++;
                current.Append(c);
            }
            else if (c == '}' || c == ']')
            {
                bracketDepth--;
                current.Append(c);
            }
            else if (c == '|' && bracketDepth == 0)
            {
                if (current.Length > 0)
                {
                    parts.Add(current.ToString());
                    current.Clear();
                }
            }
            else
            {
                current.Append(c);
            }
        }

        if (current.Length > 0)
        {
            parts.Add(current.ToString());
        }

        return parts;
    }

    private (string Method, string Url) ParseMethodAndUrl(string urlPart)
    {
        string method = "GET";
        string url = urlPart.Trim();

        if (urlPart.Contains(':'))
        {
            var firstColonIndex = urlPart.IndexOf(':');
            var beforeColon = urlPart.Substring(0, firstColonIndex).Trim().ToUpper();

            var validMethods = new[] { "GET", "POST", "PUT", "DELETE", "PATCH", "HEAD", "OPTIONS" };
            if (validMethods.Contains(beforeColon))
            {
                method = beforeColon;
                url = urlPart.Substring(firstColonIndex + 1).Trim();
            }
        }

        return (method, url);
    }

    private (string Url, List<Dictionary<string, string>> QueryParams) ParseQueryParameters(string url)
    {
        var queryParams = new List<Dictionary<string, string>>();
        var finalUrl = url;

        if (url.Contains('?'))
        {
            var urlParts = url.Split('?', 2);
            finalUrl = urlParts[0];
            var queryString = urlParts[1];

            var queryPairs = queryString.Split('&');
            foreach (var pair in queryPairs)
            {
                if (pair.Contains('='))
                {
                    var kvp = pair.Split('=', 2);
                    queryParams.Add(new Dictionary<string, string>
                    {
                        { "name", kvp[0].Trim() },
                        { "value", kvp.Length > 1 ? kvp[1].Trim() : "" }
                    });
                }
            }
        }

        return (finalUrl, queryParams);
    }

    private (List<Dictionary<string, string>> Headers, List<Dictionary<string, string>> BodyParams, string? JsonBody, int? Timeout) ParseHttpOptions(List<string> parts)
    {
        var headers = new List<Dictionary<string, string>>();
        var bodyParams = new List<Dictionary<string, string>>();
        string? jsonBody = null;
        int? timeout = null;

        for (int i = 1; i < parts.Count; i++)
        {
            var part = parts[i].Trim();

            if (part.StartsWith("header:", StringComparison.OrdinalIgnoreCase))
            {
                ParseKeyValueOption(part.Substring(7), headers);
            }
            else if (part.StartsWith("body:", StringComparison.OrdinalIgnoreCase))
            {
                var bodyContent = part.Substring(5).Trim();

                // Auto-detect JSON: if body starts with { or [, treat as JSON
                if ((bodyContent.StartsWith('{') && bodyContent.EndsWith('}')) ||
                    (bodyContent.StartsWith('[') && bodyContent.EndsWith(']')))
                {
                    jsonBody = bodyContent;
                }
                else
                {
                    ParseKeyValueOption(bodyContent, bodyParams);
                }
            }
            else if (part.StartsWith("timeout:", StringComparison.OrdinalIgnoreCase))
            {
                var timeoutStr = part.Substring(8).Trim();
                if (int.TryParse(timeoutStr, out int parsedTimeout))
                {
                    timeout = parsedTimeout;
                }
            }
        }

        return (headers, bodyParams, jsonBody, timeout);
    }

    private void ParseKeyValueOption(string content, List<Dictionary<string, string>> targetList)
    {
        if (content.Contains('='))
        {
            var split = content.Split('=', 2);
            targetList.Add(new Dictionary<string, string>
            {
                { "name", split[0].Trim() },
                { "value", split.Length > 1 ? split[1].Trim() : "" }
            });
        }
    }

    private Dictionary<string, object> BuildHttpNodeParameters(
        string url,
        string method,
        List<Dictionary<string, string>> queryParams,
        List<Dictionary<string, string>> headers,
        List<Dictionary<string, string>> bodyParams,
        string? jsonBody,
        int? timeout)
    {
        var options = new Dictionary<string, object>
        {
            { "splitIntoItems", false }
        };

        if (timeout.HasValue)
        {
            options["timeout"] = timeout.Value;
        }

        var parameters = new Dictionary<string, object>
        {
            { "url", url },
            { "requestMethod", method },
            { "options", options },
            { "headerParametersUi", new Dictionary<string, object> {
                { "parameter", headers.ToArray() }
            }},
            { "queryParametersUi", new Dictionary<string, object> {
                { "parameter", queryParams.ToArray() }
            }}
        };

        // Use JSON body if detected, otherwise use form parameters
        if (!string.IsNullOrEmpty(jsonBody))
        {
            parameters["sendBody"] = true;
            parameters["specifyBody"] = "json";
            parameters["jsonBody"] = jsonBody;
        }
        else
        {
            parameters["bodyParametersUi"] = new Dictionary<string, object>
            {
                { "parameter", bodyParams.ToArray() }
            };
        }

        return parameters;
    }

    private N8nNode ParseDetailedIfNode(string spec, int index)
    {
        try
        {
            // Format: if[value1:value2:operator]
            // Example: if[$json.age:18:largerEqual] or if[$json.name:ozlem:equal]
            var startBracket = spec.IndexOf('[');
            var endBracket = spec.LastIndexOf(']');

            if (startBracket == -1 || endBracket == -1 || startBracket >= endBracket)
            {
                throw new NodeParsingException(
                    "IF node specification is malformed. Expected format: 'if[value1:value2:operator]'",
                    spec,
                    index);
            }

            var content = spec.Substring(startBracket + 1, endBracket - startBracket - 1);

            if (string.IsNullOrWhiteSpace(content))
            {
                throw new NodeParsingException(
                    "IF node condition cannot be empty. Expected format: 'if[value1:value2:operator]'",
                    spec,
                    index);
            }

            // Split by : to get value1, value2, and operator
            var parts = content.Split(':', 3);

            if (parts.Length < 2)
            {
                throw new NodeParsingException(
                    "IF node must specify at least two values to compare. Expected format: 'if[value1:value2:operator]'",
                    spec,
                    index);
            }

            string value1 = parts.Length > 0 ? parts[0].Trim() : "";
            string value2 = parts.Length > 1 ? parts[1].Trim() : "";
            string operationInput = parts.Length > 2 ? parts[2].Trim().ToLower() : "equal";

            if (string.IsNullOrWhiteSpace(value1))
            {
                throw new NodeParsingException(
                    "IF node value1 cannot be empty",
                    spec,
                    index);
            }


            string operation = operationInput switch
            {
                "equals" or "equal" => "equal",
                "notequals" or "notequal" => "notEqual",
                "contains" => "contains",
                "notcontains" => "notContains",
                "startswith" => "startsWith",
                "notstartswith" => "notStartsWith",
                "endswith" => "endsWith",
                "notendswith" => "notEndsWith",
                "regex" => "regex",
                "notregex" => "notRegex",
                "larger" => "larger",
                "largerequal" => "largerEqual",
                "smaller" => "smaller",
                "smallerequal" => "smallerEqual",
                "isempty" => "isEmpty",
                "isnotempty" => "isNotEmpty",
                _ => "equal" // Default
            };


            var nodeId = Guid.NewGuid().ToString();
            var nodeName = $"IF{index + 1}";
            var position = CalculateNodePosition(index);

            var parameters = new Dictionary<string, object>
            {
                { "conditions", new Dictionary<string, object>
                    {
                        { "string", new[]
                            {
                                new Dictionary<string, object>
                                {
                                    { "value1", value1 },
                                    { "operation", operation },
                                    { "value2", value2 }
                                }
                            }
                        }
                    }
                }
            };

            return new N8nNode
            {
                Id = nodeId,
                Name = nodeName,
                Type = "n8n-nodes-base.if",
                Parameters = parameters,
                Position = position
            };
        }
        catch (NodeParsingException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new NodeParsingException(
                $"Failed to parse IF node specification: {ex.Message}",
                spec,
                index);
        }
    }

    private N8nNode GenerateNode(string nodeType, int index)
    {
        var nodeId = Guid.NewGuid().ToString();
        var normalizedNodeType = nodeType.ToLower().Trim();

        var displayName = ResolveDisplayName(normalizedNodeType);

        var nodeName = $"{displayName.Replace(" ", "")}{index + 1}";

        var parameters = GetNodeParameters(normalizedNodeType);
        var n8nNodeType = GetN8nNodeType(normalizedNodeType);
        var position = CalculateNodePosition(index);

        return new N8nNode
        {
            Id = nodeId,
            Name = nodeName,
            Type = n8nNodeType,
            Parameters = parameters,
            Position = position
        };
    }

    private (N8nNode Node, string Name) GenerateTriggerNode(string triggerId, string triggerType, string workflowName)
    {
        var normalizedTriggerType = triggerType.ToLower().Trim();

        var (parameters, n8nType, displayName, webhookId) = GetTriggerNodeConfig(normalizedTriggerType, workflowName);

        var node = new N8nNode
        {
            Id = triggerId,
            Name = displayName,
            Type = n8nType,
            Parameters = parameters,
            Position = new[] { 250.0, 300.0 },
            WebhookId = webhookId
        };

        return (node, displayName);
    }

    private (Dictionary<string, object> parameters, string n8nType, string displayName, string? webhookId) GetTriggerNodeConfig(string triggerType, string workflowName)
    {
        var webhookId = Guid.NewGuid().ToString();

        return triggerType switch
        {
            "webhook" => (
                new Dictionary<string, object> {
                    { "httpMethod", "POST" },
                    { "path", workflowName.ToLower().Replace(" ", "-") },
                    { "options", new { } }
                },
                "n8n-nodes-base.webhook",
                "Webhook",
                webhookId
            ),

            "manual" or "manualtrigger" => (
                new Dictionary<string, object>(),
                "n8n-nodes-base.manualTrigger",
                "Manual Trigger",
                null
            ),

            "schedule" or "cron" or "scheduletrigger" => (
                new Dictionary<string, object> {
                    { "rule", new Dictionary<string, object> {
                        { "limit", new [] {
                            new Dictionary<string, object> {
                                { "field", "hours" },
                                { "hoursInterval", 1 }
                            }
                        }}
                    }}
                },
                "n8n-nodes-base.scheduleTrigger",
                "Schedule Trigger",
                null
            ),

            "slack" or "slacktrigger" => (
                new Dictionary<string, object> {
                    { "triggerOn", "message" }
                },
                "n8n-nodes-base.slackTrigger",
                "Slack Trigger",
                null
            ),

            "telegram" or "telegramtrigger" => (
                 new Dictionary<string, object> {
                    { "updates", new[] { "message" } }
                },
                "n8n-nodes-base.telegramTrigger",
                "Telegram Trigger",
                null
            ),

            "discord" or "discordtrigger" => (
                 new Dictionary<string, object> {
                    { "events", new[] { "messageCreate" } }
                },
                "n8n-nodes-base.discordTrigger",
                "Discord Trigger",
                null
            ),

            "github" or "githubtrigger" => (
                new Dictionary<string, object> {
                    { "events", new[] { "push" } }
                },
                "n8n-nodes-base.githubTrigger",
                "Github Trigger",
                null
            ),

            "email" or "emailtrigger" or "imap" => (
                new Dictionary<string, object>(),
                "n8n-nodes-base.emailReadImap",
                "Email Trigger",
                null
            ),

            _ => (
                new Dictionary<string, object> {
                    { "httpMethod", "POST" },
                    { "path", workflowName.ToLower().Replace(" ", "-") },
                    { "options", new { } }
                },
                "n8n-nodes-base.webhook",
                "Webhook",
                webhookId
            )
        };
    }

    private string GetN8nNodeType(string nodeType)
    {
        return nodeType switch
        {
            "http" => "n8n-nodes-base.httpRequest",
            "httprequest" => "n8n-nodes-base.httpRequest",
            "email" => "n8n-nodes-base.emailSend",
            "emailsend" => "n8n-nodes-base.emailSend",
            "schedule" => "n8n-nodes-base.scheduleTrigger",
            "cron" => "n8n-nodes-base.scheduleTrigger",
            "manual" => "n8n-nodes-base.manualTrigger",
            "mssql" => "n8n-nodes-base.microsoftSql",
            "postgre" => "n8n-nodes-base.postgres",
            "postgresql" => "n8n-nodes-base.postgres",
            "gmail" => "n8n-nodes-base.gmail",
            "if" => "n8n-nodes-base.if",
            "switch" => "n8n-nodes-base.switch",
            _ => $"n8n-nodes-base.{nodeType}"
        };
    }

    private Dictionary<string, object> GetNodeParameters(string nodeType)
    {
        return nodeType switch
        {
            "http" or "httprequest" => new Dictionary<string, object> {
                { "url", "https://api.example.com" },
                { "requestMethod", "GET" },
                { "options", new Dictionary<string, object> {
                    { "splitIntoItems", false }
                }},
                { "headerParametersUi", new Dictionary<string, object> {
                    { "parameter", new object[] { } }
                }},
                { "queryParametersUi", new Dictionary<string, object> {
                    { "parameter", new object[] { } }
                }}
            },

            "code" => new Dictionary<string, object> {
                { "jsCode", "// Add your code here\nreturn $input.all();" }
            },

            "set" => new Dictionary<string, object> {
                { "options", new { } }
            },

            "if" => new Dictionary<string, object> {
                { "conditions", new {
                    @string = new[] {
                        new { value1 = "", value2 = "" }
                    }
                }}
            },

            "switch" => new Dictionary<string, object> {
                { "rules", new { rules = new object[] { } } }
            },

            "slack" => new Dictionary<string, object> {
                { "authentication", "accessToken" },
                { "select", "channel" },
                { "channelId", "" },
                { "text", "" }
            },

            "discord" => new Dictionary<string, object> {
                { "content", "" }
            },

            "telegram" => new Dictionary<string, object> {
                { "chatId", "" },
                { "text", "" }
            },

            "gmail" => new Dictionary<string, object> {
                { "resource", "message" },
                { "operation", "send" }
            },

            "notion" => new Dictionary<string, object> {
                { "resource", "page" },
                { "operation", "create" }
            },

            "webhook" => new Dictionary<string, object> {
                { "httpMethod", "POST" },
                { "path", "" },
                { "options", new { } }
            },

            _ => new Dictionary<string, object>()
        };
    }

    private Dictionary<string, N8nConnection> BuildConnectionsWithBranches(
        N8nNode triggerNode,
        List<N8nNode> nodesList,
        Dictionary<string, (List<N8nNode> trueBranch, List<N8nNode> falseBranch)> branchInfo)
    {
        var connections = new Dictionary<string, N8nConnection>();

        if (nodesList.Count == 0)
        {
            return connections;
        }

        connections[triggerNode.Name] = new N8nConnection
        {
            Main = new List<List<N8nConnectionData>> {
                new List<N8nConnectionData> {
                    new N8nConnectionData { Node = nodesList[0].Name, Type = "main", Index = 0 }
                }
            }
        };


        var processedNodes = new HashSet<string>();

        foreach (var node in nodesList)
        {
            if (processedNodes.Contains(node.Name)) continue;

            if (node.Type == "n8n-nodes-base.if" && branchInfo.ContainsKey(node.Name))
            {
                var (trueBranch, falseBranch) = branchInfo[node.Name];

                var trueConnections = new List<N8nConnectionData>();
                var falseConnections = new List<N8nConnectionData>();

                if (trueBranch.Count > 0)
                {
                    trueConnections.Add(new N8nConnectionData
                    {
                        Node = trueBranch[0].Name,
                        Type = "main",
                        Index = 0
                    });

                    for (int i = 0; i < trueBranch.Count - 1; i++)
                    {
                        connections[trueBranch[i].Name] = new N8nConnection
                        {
                            Main = new List<List<N8nConnectionData>> {
                                new List<N8nConnectionData> {
                                    new N8nConnectionData { Node = trueBranch[i + 1].Name, Type = "main", Index = 0 }
                                }
                            }
                        };
                        processedNodes.Add(trueBranch[i].Name);
                    }
                    if (trueBranch.Count > 0)
                    {
                        processedNodes.Add(trueBranch[trueBranch.Count - 1].Name);
                    }
                }

                if (falseBranch.Count > 0)
                {
                    falseConnections.Add(new N8nConnectionData
                    {
                        Node = falseBranch[0].Name,
                        Type = "main",
                        Index = 0
                    });

                    for (int i = 0; i < falseBranch.Count - 1; i++)
                    {
                        connections[falseBranch[i].Name] = new N8nConnection
                        {
                            Main = new List<List<N8nConnectionData>> {
                                new List<N8nConnectionData> {
                                    new N8nConnectionData { Node = falseBranch[i + 1].Name, Type = "main", Index = 0 }
                                }
                            }
                        };
                        processedNodes.Add(falseBranch[i].Name);
                    }
                    if (falseBranch.Count > 0)
                    {
                        processedNodes.Add(falseBranch[falseBranch.Count - 1].Name);
                    }
                }

                connections[node.Name] = new N8nConnection
                {
                    Main = new List<List<N8nConnectionData>>
                    {
                        trueConnections,  
                        falseConnections 
                    }
                };

                processedNodes.Add(node.Name);
            }
            else
            {
          
                var currentIndex = nodesList.IndexOf(node);
                if (currentIndex >= 0 && currentIndex < nodesList.Count - 1 && !processedNodes.Contains(node.Name))
                {
                    N8nNode? nextNode = null;
                    for (int j = currentIndex + 1; j < nodesList.Count; j++)
                    {
                        var candidateNode = nodesList[j];
                        bool isInBranch = branchInfo.Values.Any(b =>
                            b.trueBranch.Contains(candidateNode) || b.falseBranch.Contains(candidateNode));

                        if (!isInBranch)
                        {
                            nextNode = candidateNode;
                            break;
                        }
                    }

                    if (nextNode != null)
                    {
                        connections[node.Name] = new N8nConnection
                        {
                            Main = new List<List<N8nConnectionData>> {
                                new List<N8nConnectionData> {
                                    new N8nConnectionData { Node = nextNode.Name, Type = "main", Index = 0 }
                                }
                            }
                        };
                    }

                    processedNodes.Add(node.Name);
                }
            }
        }

        return connections;
    }
}
