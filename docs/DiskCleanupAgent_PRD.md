# **Product Requirements Document**

Windows Disk Cleanup AI Agent

Version 1.0 | December 2025

# **Executive Summary**

This document outlines the requirements for an AI-powered Windows disk cleanup application. The agent intelligently analyzes disk usage, identifies cleanup opportunities, and executes deletions with user approval. The system uses a multi-agent architecture where an orchestrator agent dispatches general-purpose search agents to prevent context window pollution during large file system scans.

# **Problem Statement**

Windows users accumulate gigabytes of unnecessary files over time: temporary files, browser caches, duplicate downloads, forgotten installers, and abandoned project folders. Existing cleanup tools are either too aggressive (risking data loss) or too conservative (missing significant cleanup opportunities). Users lack the time and expertise to manually audit their file systems.

# **Goals**

1. Provide intelligent, context-aware disk cleanup recommendations  
2. Never delete files without explicit user approval  
3. Explain reasoning for each cleanup suggestion in plain language  
4. Handle novel cleanup scenarios without requiring code changes  
5. Maintain performant LLM interactions through context isolation

# **User Stories**

1. **Quick Cleanup:** As a user, I want to free up space on my drive with minimal effort, so I can continue working without running out of storage.  
2. **Targeted Search:** As a user, I want to ask the agent to find specific types of files (e.g., "find large video files I haven't watched"), so I can make informed decisions about what to remove.  
3. **Safe Review:** As a user, I want to review all proposed deletions before they happen, so I don't accidentally lose important files.  
4. **Understand Recommendations:** As a user, I want to understand why each file is suggested for deletion, so I can trust the agent's judgment.

# **System Architecture**

## **Overview**

The system employs a two-tier agent architecture: an Orchestrator Agent that plans and coordinates cleanup operations, and a general-purpose Search Agent that executes file system investigations. This separation prevents context window pollution—when a search returns thousands of file paths, only a summary propagates back to the orchestrator.

## **Agent Responsibilities**

### **Orchestrator Agent**

The orchestrator interprets user requests, formulates search strategies, aggregates results, and builds the final cleanup proposal. It never directly accesses the file system.

**Tools:**

* **DispatchSearchAgent(goal: string)** — Spawns a search agent with a natural language objective and receives a structured summary  
* **BuildProposal(items: CleanupItem\[\])** — Compiles findings into a reviewable cleanup proposal  
* **AskUser(question: string)** — Requests clarification or preferences from the user

### **Search Agent**

A general-purpose investigator that receives natural language goals and determines how to accomplish them. Each invocation runs in an isolated context, processes potentially thousands of files, and returns only a summary with actionable items.

**Tools:**

* **ListDirectory(path, recursive?, pattern?)** — Enumerates files and folders  
* **GetFileInfo(path)** — Returns size, dates, owner, attributes  
* **ComputeHash(path)** — SHA256 hash for duplicate detection  
* **GetFolderSize(path)** — Recursive size calculation  
* **FindFilesByAge(path, olderThanDays)** — Filters by last access/modified date  
* **FindFilesBySize(path, minBytes)** — Filters by minimum size  
* **FindFilesByExtension(path, extensions\[\])** — Filters by file type  
* **GetKnownFolderPath(name)** — Resolves Windows special folders (Downloads, Temp, etc.)  
* **IsSystemProtected(path)** — Checks if path is a protected system location  
* **AddToResults(items\[\])** — Accumulates cleanup candidates  
* **Complete(summary)** — Finalizes and returns results to orchestrator

# **Data Models**

## **CleanupItem**

| Property | Type | Description |
| :---- | :---- | :---- |
| Path | string | Full path to file or directory |
| SizeBytes | long | Size in bytes |
| Category | string | Classification: TempFile, BrowserCache, Duplicate, LargeFile, OldInstaller, etc. |
| Reasoning | string | Human-readable explanation of why this was flagged |
| Risk | RiskLevel | Low, Medium, or High |
| SelectedByDefault | bool | Pre-checked in UI for low-risk items |

## **ScanResult**

| Property | Type | Description |
| :---- | :---- | :---- |
| Goal | string | Original search objective |
| Summary | string | Human-readable summary of findings |
| Items | List\<CleanupItem\> | Deletable items found |
| Success | bool | Whether search completed successfully |
| Error | string? | Error message if failed |

## **CleanupProposal**

| Property | Type | Description |
| :---- | :---- | :---- |
| Summary | string | Overall findings summary |
| Items | List\<CleanupItem\> | All cleanup candidates |
| TotalBytesRecoverable | long | Sum of all item sizes |

# **Approval Workflow**

All deletions require explicit user approval. The workflow proceeds through four phases:

1. **Analyze:** Orchestrator dispatches search agents to investigate the file system  
2. **Propose:** Orchestrator aggregates findings into a CleanupProposal  
3. **Review:** User reviews proposal in WinForms UI, selecting/deselecting items  
4. **Execute:** Approved items are deleted (moved to Recycle Bin by default)

# **User Interface**

The application uses WinForms for a native Windows experience. The interface prioritizes clarity and safety over aesthetics.

## **Main Components**

* **Command Input:** Text field for user requests (e.g., "Clean up my C: drive" or "Find duplicate photos")  
* **Status Panel:** Shows current agent activity, search progress, and summaries  
* **Proposal Grid:** DataGridView with columns: Checkbox, Path, Size, Category, Risk, Reasoning  
* **Quick Actions:** "Select All Low Risk", "Deselect All", "Expand Categories"  
* **Summary Bar:** Total selected count and recoverable space  
* **Execute Button:** Triggers deletion of selected items with confirmation dialog

# **Technical Stack**

| Component | Technology |
| :---- | :---- |
| Language | C\# / .NET 8 |
| UI Framework | WinForms |
| AI Framework | Microsoft Semantic Kernel |
| LLM Provider | Anthropic Claude API (configurable) |
| File System | System.IO, Shell32 COM (Recycle Bin) |

# **Project Structure**

**DiskCleanupAgent/**

├── src/  
├── DiskCleanupAgent.Core/  
├── Models/ (CleanupItem, ScanResult, CleanupProposal, RiskLevel)  
├── Agents/ (OrchestratorAgent, SearchAgent)  
├── Tools/  
├── Orchestrator/ (DispatchSearchAgentTool, BuildProposalTool, AskUserTool)  
└── Search/ (ListDirectoryTool, GetFileInfoTool, etc.)  
├── Execution/ (CleanupExecutor)  
└── Services/ (ILlmService, AnthropicLlmService)  
└── DiskCleanupAgent.UI/  
├── MainForm.cs  
└── ProposalReviewControl.cs  
└── tests/

# **Safety Considerations**

## **Protected Paths**

The following locations are hardcoded as off-limits and will never appear in proposals: C:\\Windows, C:\\Program Files, C:\\Program Files (x86), System Volume Information, $Recycle.Bin (directly), boot files, and any path containing system32.

## **Deletion Behavior**

* Default deletion method: Move to Recycle Bin (recoverable)  
* Permanent deletion requires explicit opt-in per session  
* Files currently in use are skipped with notification

## **Risk Classification**

* **Low:** Temp files older than 30 days, browser cache, Windows Update cache, empty folders  
* **Medium:** Downloads older than 90 days, duplicate files, large media files not accessed recently  
* **High:** Anything in user document folders, config files, items the agent is uncertain about

# **Risks and Mitigations**

1. **Data Loss:** Mitigated by mandatory approval workflow and Recycle Bin default  
2. **LLM Hallucination:** Search agent tools validate paths exist before returning; UI shows actual file system data  
3. **Context Overflow:** Mitigated by isolated search agent contexts; only summaries propagate  
4. **API Costs:** Search agents use smaller/cheaper models; orchestrator uses more capable model  
5. **Performance:** File enumeration runs async; UI remains responsive; progress shown to user

# **Success Metrics**

1. Zero accidental deletions of user-valued files  
2. Average 5GB+ recoverable space identified per scan  
3. 90%+ of low-risk suggestions accepted by users  
4. Sub-60-second time to first proposal for typical drives  
5. User can understand reasoning for every suggestion

# **Future Considerations**

* Scheduled automated scans with notification-only mode  
* Cloud storage integration (OneDrive, Google Drive analysis)  
* Learning from user accept/reject patterns to improve suggestions  
* System restore point creation before large cleanups  
* Network drive and NAS support