# Security and privacy

The optional [GhostCursor browser extension](ghost/browser/README.md) uses Manifest V3 with only `activeTab` and `scripting`. After a toolbar action it examines the focused top-frame textarea or an explicitly named, multi-line editable div (plain text or a supported paragraph structure) on HTTPS or a loopback HTTP page. A one-use ticket links the target document and DOM node to the initiating review window and tab. The review shows the origin and a plain-text field label. It accepts a manually chosen local UTF-8 file of up to 16,000 bytes and 4,000 UTF-16 code units. A separate confirmation permits one write to this inactive tab. A separate choice permits a window switch or activation of one other working tab in the same focused window within twelve seconds. The latter uses the activation ID and browser tab state. No script runs in the working tab. The editor receives a single text node. The extension never parses the file as markup. There is no permanent host grant, network client, clipboard, extension history, native messaging host or submit action. The export remains on disk. Once approved, the target page receives the reviewed text in a cancellable `beforeinput` event and can read, save or transmit it even if it rejects the edit. The extension rechecks the target and deadline after the page handlers. Only a completed insertion generates its `input` event. Field heuristics cannot identify all sensitive destinations. A later page change or lost confirmation requires inspection without a retry.

For an interior blank line the isolated script retains the existing textarea value (up to 16,000 UTF-16 code units) for comparison in the target document. The review receives the line number instead of the surrounding text. Field captions exclude nested inputs and editors. The extension requires a collapsed selection, an unchanged value, a separate user confirmation of the line and a final approval. It inserts at a zero-width position. Edits in the review tab reset that confirmation. Corrections stay in memory and the extension checks the original file again before delivery.

For a formatted editor the script binds the original empty paragraph, its position and a collapsed caret. Only a bounded sequence of direct paragraphs with text, line breaks or simple emphasis qualifies. Mutations elsewhere in that editor also invalidate approval. The review receives the paragraph number. Changes within the editor during the immediate input check require manual inspection.

The Windows calendar and text exports require a new local file and recheck approval before committing it. The classic Outlook preview checks a newly created item for prefilled content, recipients and attachments before adding draft data and checks recipients and attachments again before display. It does not send mail or invitations. Outlook and add-ins can independently change or save the item.

The desktop companion re-reads the same Excel selection while a live Word or PowerPoint preview is visible. It checks workbook, sheet and address before reading values. Pinning creates an in-memory copy separate from the live preview.

The optional VS Code extension runs in a trusted local editor. It accepts a chosen UTF-8 text file or watches file names in one selected directory for up to two minutes. The naming pattern does not authenticate the producer. The preview shows the paths and the proposed text. Only a separate confirmation applies one edit. The optional across-tabs mode can hold up to four such reservations. Ordinary review requires the same active target at preview and commit. Only the side-by-side review can edit an inactive target, and only for an across-tabs reservation in a different visible group. Both commands require exactly one visible target view, the same working editor, a vacant unselected line, unchanged target version and unchanged source. The edit uses the original editor without opening a path or changing tabs. The extension neither sends data to a service nor executes the text. Other extensions, editor auto-save and folder sync may process changes. The export stays on disk. The reservation list can request the same review. Selecting a row never authorizes an edit. A changed document, target line, source or review state invalidates its actions.

The Windows preview can send a separately entered search to the Europe PMC REST endpoint at www.ebi.ac.uk after an explicit click. The query goes in the URL and may be logged by the service or network intermediaries. A search sends the typed keywords with fixed filters. To check the excerpts it then sends up to ten validated numeric PubMed identifiers to eutils.ncbi.nlm.nih.gov together in a single HTTPS query. For a transient timeout, connection failure or HTTP 408, 500, 502, 503 or 504, the affected GET may be repeated once with the same parameters. HTTP 429 or a Retry-After response stops automatic retries. Requests to each service are paced across jobs. Feedback omits query strings and server diagnostics. Neither service receives cookies or default credentials. Redirects are disabled. The XML reader ignores the DTD and resolves no external resources. Selection text, project data and credentials are excluded. Results are untrusted plain text. The application does not open result links or run retrieved instructions. Canceling discards late results. Each job retains up to three search results in memory until deleted or paused.

The local pipe also accepts Word or Excel preview requests. A single-use review expires after two minutes. An Office range stays on the Office worker for target checks. Each job may park one unapproved Word, Excel or PowerPoint target. Redisplay uses the original deadline. A separate review button allows a native write to this target while another supported Office, browser or text editor window stays in front. Two documents in one Office process must use different windows. Multiple views of the target document remain blocked. The companion checks the foreground window handle, class, visibility, process ID and start time without reading browser or editor titles or contents and rechecks the target and selection before writing. The desktop handoff supports background insertion of an anchored slide series in PowerPoint. Browser and Outlook targets have no such background button. Local job directions cannot approve or start a search. Office checks and writes are separate calls with a residual race. The native browser handoff requires the field permission and a focused empty compatible control. A site may react to a field change. Outlook may sync a new draft. The editor and mail adapters stage a file beside the requested destination and use a non-replacing move. EML export uses constant headers and a base64 plain-text body. It does not open or send the file. A crash may leave a temporary file. The optional profile counts output categories, including the shape of spreadsheets. Disabling learning prevents updates in memory as well as on disk. See [adapter details](ghost/ADAPTER.md).

A numeric table review binds the captured worksheet and exact rectangle. It accepts up to 41 rows by 6 columns including labels. It refuses overlapping selections, hidden or merged cells, formulas, comments, data validation, conflicting formats and sheets with structured tables, pivot tables or query tables. A single Value2 assignment writes literal labels and finite numbers, with no formulas, formatting commands or clipboard use. The companion checks types and values after writing. A failed check leaves the result for manual inspection because retrying or clearing the range could destroy a concurrent edit.

While an Excel review is visible in the foreground workbook, the Office worker samples sheet and workbook identity, protection, window count and selection ownership without reading values from the working sheet. The explicit other-sheet action requires the original workbook, one window, a single selected worksheet and a different active sheet. The original worksheet object, name, visibility and cell range remain bound. A change to the working sheet during execution interrupts the operation on the next check. No command, sheet change or timer can grant write access. Single cells and ranges reject legacy notes and threaded comments. Large range checks poll for cancellation between rows. Reviewed writes recheck the foreground, job generation and deadline after the last Office scan.

The Windows preview accepts a bounded slide position or cancellation from Opensky over its inherited pipe. Only the local review button can approve writing that series into PowerPoint. The review binds a draft snapshot to a window, document and slide position for up to two minutes. The host checks the target before insertion and checks progress between slides. These checks do not capture every formatting change. A partial edit can remain after interruption. Recognized placement commands from the bar or final local transcripts are handled before model routing. Speech recognition can miss the command prefix. Unrecognized speech follows the ordinary assistant settings and may reach the selected provider. Use the card with automatic drafting disabled for local-only placement.

On Windows, approving a native chart creates a temporary single-slide presentation with the selected labels and values in an embedded workbook. PowerPoint inserts the prepared slide after the reviewed slide, even if the original slide was blank. The part is created under LocalApplicationData as `GhostCursor-<random ID>.pptx` with exclusive write access. The writer attempts deletion on success and failure. A crash or locked file can leave a local copy. PowerPoint may synchronize the target through the user's existing Office settings. The test for simultaneous edits uses only a new local presentation and records pass/fail results without the contents of the system clipboard or names of other windows.

Office automation is cooperative. An in-flight call can finish after a pause. A failed verification of a live chart or table leaves it in place. Series cleanup checks page position, active slide, comments, notes, shape identity, geometry, text, alternative text and selected formatting properties before removing its own new pages. These checks cannot cover every Office property or eliminate the interval between inspection and deletion. Check the target after an interrupted operation.

In the Windows development build, **Parallel** holds up to four jobs, each with a source snapshot (including any linked excerpts), local drafts and a personal addition in memory beyond the ordinary 45-second expiry. Deletion, pause, account reset and closing discard the bundle. A model request for this snapshot requires a separate click, uses only the single permitted original source and optionally approved style fields, and can continue through a window change. Multi-source work, extra app selections, spreadsheets, tables and the personal addition stay local in this mode. The normal live observer has its own separate automatic drafting preference. **Im Hintergrund** returns to that observer. When saving a draft the user chooses the destination. A folder may sync files externally. New DOCX and PPTX files contain editable text. Treat them as sensitive, especially the original and the personal addition.

The Windows companion in this fork starts paused. See [GhostCursor data flows](ghost/README.md). It can receive final replies from Opensky via inherited pipes. It can ask the same provider to draft text when requested or after a separate opt-in for automatic drafts. Account credentials stay in Opensky. Draft requests send the selected source text, never an image or file list. Model responses are rendered as plain text with no desktop actions. The local pattern filter cannot identify all sensitive data. Disable automatic drafting while working with private material.

GhostCursor 0.4 derives a local pseudonym from the connected Codex account with a random installation salt stored in the Opensky user data directory. Neither the account address nor raw skill metadata goes to the companion. On demand the host inspects enabled skill names and descriptions and sends fixed categories and bounded styling fields. No skill is invoked. The personal design and optional usage counts live in separate device-local files. User profiles on a shared Windows login are not a security boundary. Context sharing only sends a task identifier to the host. A linked draft stays local. A single-source draft may include fixed style instructions after a separate opt-in. When the ChatGPT profile cannot be verified, the companion stays local. A changed identity blocks the old session’s draft and answer handoff. No previous excerpt, skill text or project name is added to the model request.

Learning is off by default, including in-memory chart adaptation. An unresolved ChatGPT identity cannot enable it. Switching projects clears learning, linked context and model opt-ins. The learning view reads the chosen scope on demand and shows weighted category totals. Deletion requires a second action and a matching on-disk snapshot. The companion rejects invalid project slots and refuses to learn from malformed profiles. It stages updates in newly created files and checks the previous contents before replacing a profile. These checks cover stale settings and accidental conflicts. They do not isolate applications running as the same Windows user.

The optional Windows fallback reads a focused selection in other applications locally. Selected text in those apps and combined two-source drafts cannot be sent by the companion to a model. Filling a verified empty field and opening a new Outlook inspector require individual clicks. A destination may process or synchronize text as soon as it is inserted. An opt-in learning profile uses local numeric topic, application and action IDs plus counters. No question text crosses the host pipe as metadata.

[Report a vulnerability privately on GitHub](https://github.com/saadkamal/opensky/security/advisories/new). Include the version, your desktop setup, steps to reproduce the problem with sample data and the likely impact. Keep keys, recordings, personal screenshots and exploit details out of public issues. Security fixes target the latest release.

Use that channel for suspected approval bypasses, unintended data sharing, exposed credentials or compromised downloads. If a key was exposed, revoke it at the provider. Never send the key in a report. The [maintainer](GOVERNANCE.md) will follow up privately, verify the affected versions and coordinate a fix and disclosure with the reporter. Please wait for coordinated disclosure before publishing details.

## Reviewing contributions

Review the latest diff, including tests, generated files, workflow changes and instructions for coding agents. A passing build is only part of the evidence. Ask for a regression test that exercises the failure as well as the successful path.

| If a change touches… | Check before merging |
| --- | --- |
| Clicks, typing or replay | Stop during a wait, change focus and replace the target. No later input should reach the desktop. See [input tests](test/input-guard.test.js) and [workflow tests](test/workflows.test.js). |
| Renderer or approval | Keep sandboxing and context isolation. The command bar cannot approve its own actions, and a broken preview must cancel. See [preload tests](test/preload.test.js) and [Electron smoke checks](scripts/smoke-controls.js). |
| Providers or capture | Document what leaves the computer and when sharing ends. Check credential isolation, redirects, cancellation and cleanup using synthetic data. See [provider tests](test/provider-environment.test.js) and [gateway tests](test/custom-gateway.test.js). |
| Dependencies, CI or releases | Explain new code and permissions. Inspect install hooks, scripts and lockfile changes. Preserve [update verification](test/updates.test.js) and [packaged file checks](test/verify-sources.test.js). |

Before approving a fork’s workflow, inspect what will run. Use read-only permissions and disposable runners for untrusted code. Keep signing and publishing separate. Pin actions to full commit SHAs. Never run PR code in a privileged workflow or give it secrets. See [GitHub’s secure use guide](https://docs.github.com/en/actions/reference/security/secure-use).

## Before you let Opensky act

Opensky can click and type in apps with your desktop permissions. A model can misread a request, pick the wrong window or follow malicious instructions on a page. Opensky uses local approval checks for model actions. The app can’t determine every consequence of a shortcut or click. Keep private windows closed, watch each action and use a separate desktop with sample data when testing.

**Press Stop in the bar or tray to end the session.** You can use the tray even when the bar is hidden. Stop cancels pending work. It can’t undo a click or keystroke that already reached an app. On Omarchy, set up the [stop shortcut](docs/linux.md) before testing.

## What leaves your computer?

| Connection | What gets sent and where |
| --- | --- |
| Built-in commands | No model call. Screenshots replace the clipboard contents. Recordings go to local files. Clipboard managers and sync services may keep copies. Stop any live session first if you want to end sharing. |
| Ollama or MonstarX Studio | Text and screenshots go to the selected local vision server. For speech, Whisper receives command audio on this computer. An exact built-in transcript runs locally without a vision call. Whisper can mishear commands. |
| MiniCPM Live | While listening, one second of audio and a screen image at a time go to Studio’s local MiniCPM server. Replies are text only. The server writes temporary media on disk. A crash or forced exit may leave files behind. |
| ChatGPT via Codex | Prompts and selected screenshots go to ChatGPT through a local Codex process. While **Settings → Voice → Turn speech into text on this computer** is on, microphone audio stays here. It’s on by default in the macOS and Windows apps. While it’s off, voice clips go to ChatGPT if the model accepts audio. It’s off by default on Linux, even if [a Whisper server](docs/local.md#using-whisper-with-a-chatgpt-subscription) is running, and it stays off after an update if you turned it off before. The same page shows who hears you. With local transcription, exact navigation and screenshot commands run locally. Other spoken requests send the transcript and a screenshot to ChatGPT. If Whisper fails, voice stops. Opensky uses a temporary thread with a desktop tool. For identical screenshots, Opensky usually sends an unchanged-screen note with the action result and any enabled control hints. If the screen changed and the next request only waits, Opensky sends the settled image once more even if it is identical. This can add one image to the model input per screen change. Codex manages sign-in and may keep local logs or apply its own policies. |
| Private on this computer | Nothing. Whisper and the Qwen3-VL model both run here. The one-time model download comes from [Hugging Face](https://huggingface.co/Qwen/Qwen3-VL-2B-Instruct-GGUF), which receives your IP address. |
| OpenAI API | Whisper transcribes speech on this computer. For model requests, OpenAI receives your text, recent conversation, tool results and a current screenshot. Requests ask OpenAI not to store the response. Exact built-in commands bypass OpenAI. |
| OpenAI Realtime | OpenAI receives microphone audio while Opensky is listening, plus prompts and selected screen images. |
| Google AI Studio without Live | Whisper transcribes speech on this computer. For model requests, Google receives your text, recent conversation, tool results and a current screenshot. On the free plan, Google may use what you send to improve its products. |
| [OpenAI-compatible API](#custom-gateways) | The server you choose receives your prompt or transcript, custom instructions, recent conversation, tool results and current screenshots. Whisper processes microphone audio locally. Exact built-in commands bypass the server. |
| Vercel AI Gateway | The model list comes from Vercel’s public catalog without credentials. Whisper transcribes speech on this computer. For model requests, Vercel and the selected upstream provider receive your text, recent conversation, tool results and a current screenshot. Exact built-in commands bypass the gateway. |
| DeepSeek API | Whisper transcribes speech on this computer. For model requests, DeepSeek receives your text, recent conversation, tool results and a current screenshot. If a desktop call lacks a list of one to eight actions, Opensky can resend that same view once to DeepSeek to request a correction. Your key is used to list models. Exact built-in commands bypass DeepSeek. |
| OpenRouter API | OpenRouter and the providers it routes to receive text and screenshots. On macOS and Windows, Whisper transcribes speech on this computer. On Linux, they also receive voice clips if the model accepts audio. Opensky uses OpenRouter’s public catalog to list models. |
| TrustedRouter API | Opensky uses TrustedRouter’s public model catalog without credentials. For model requests, TrustedRouter and the model provider receive your prompt or transcript, custom instructions, recent conversation, tool results and current screenshots. Whisper transcribes microphone audio on this computer. Exact built-in commands bypass the gateway. |
| Gemini Live · Google AI Studio | Google receives your microphone audio and updates from your selected screen throughout a listening session. |
| Gemini Live · OpenRouter | OpenRouter and Google receive the same kinds of audio and screen updates. |

### Custom gateways

Only connect to a server you trust to see your screen and suggest desktop actions. Use HTTPS for remote servers. HTTP works on `localhost`, `127.0.0.1` and `[::1]`. Since 0.9.0, HTTP also works for private network addresses (10.x, 172.16–31.x, 192.168.x, `.local` and IPv6 local addresses). Opensky warns you first, because others on a shared network could read your screenshots and key.

**When you connect a server in setup**, Opensky asks for its model list. On a loopback address, a private IP or a `.local` address, browsing the list sends no picture. Only the model you choose receives a tiny two-color test picture when you press **Continue** or switch models in **More models**. On other addresses, Opensky tests up to four models when it fetches the list. If you type a model name, Opensky tests that model alone. It doesn’t send your screen until you ask for something.

 Opensky rejects redirects, credentials in the URL, query strings and fragments. The URL is stored in plain text, so keep secrets out of the path too.

Enter a key when you connect your server, if it needs one, or set both `OPENSKY_CUSTOM_BASE_URL` and `OPENSKY_CUSTOM_API_KEY` before starting Opensky. The environment key takes precedence only at the matching API root. Opensky never borrows a key from another provider. Changing the host, port, scheme or path clears the previous saved key and turns off automatic listening. A trailing slash makes no difference.

### Local connections

The macOS and Windows apps include a Whisper server. It starts when you first use voice, listens only on IPv4 loopback at a random port and secret path, and exits with Opensky. It needs no network access and doesn't save your audio. The local vision server in those versions works the same way. It starts only if you choose **Keep it on this Mac** or **this PC**, and has no web page, no tools and no access to your files beyond the model.

Use [trusted local servers](docs/local.md). Disable Ollama cloud features and Studio network sharing for offline use. Opensky restricts these requests to IPv4 loopback, rejects redirects and checks model metadata. The checks can catch a wrong server or model. They can’t authenticate another program running under your account. Keep other users and untrusted software away from the ports. The initial model and server downloads require internet access.

### While Gemini Live is listening

**Sharing continues through silence.** A private notification or someone talking nearby can become part of the session. Opensky samples your selected screen at up to one frame per second and sends extra images with typed commands and the results of actions. In text-only mode, it sends images on demand.

### Browser commands

[Browser commands](docs/browser.md) open one HTTPS origin in a separate, sandboxed Chromium window. The command goes directly from the bar to Opensky. Opening a site contacts it, including the address path and query. Sites can see and act on text immediately. Keep sensitive information out of addresses, commands and pages. Stop any screen sharing before typing confidential information. A visible page can appear in later screenshots.

Opensky ends its live session when you submit one of these commands. The [CLI](docs/cli.md) rejects these commands locally, even during an existing conversation. The window uses a fresh in-memory session with no preload or access to your regular browser profile. It blocks cross-origin requests, embedded pages, popups, downloads and permission prompts. Some sites won’t work. Close the window to discard the session. Stop cancels pending work and leaves the window open.

Opensky uses Chromium’s debugger inside the app, without opening a debugging port. A fixed script in an isolated world waits briefly for a single named control to settle. You can narrow a search to one named row or group. When a modal dialog is open, controls behind it are unavailable. Only the names needed for the search, including any requested option label, enter this script before approval. Replacement text waits until you approve.

Each click, text replacement or drop-down selection asks for approval by hand, even if you reduced other prompts. The site, control and any group appear with the exact text or option, or a local preview for clicks. No model can approve a step. Opensky checks selection and toggle states locally without returning field values or lists of options to the bar. A site controls its labels and can respond immediately to an action. Check the site and what happened before continuing. No action repeats automatically.

### Screen detail and stale actions

On supported desktop tool connections, the selected model may request up to three higher-detail regions during a request. Each comes from the screen already being shared. A region can reveal text too small to read in the full view. Only the crop goes to that same service for the close-up. It never goes to a second provider, a file or the clipboard. Live video does not use this tool.

The action binding stays in memory. A new observation, a cancelled request or a consumed view invalidates it. A second click needs another screen. Opensky checks the live target again after approval, including the original window for a coordinate click when available. It can still miss a visual change between the last check and dispatch.

### Active window controls

[Saved workflows](docs/commands.md#save-and-replay-a-workflow) store names and command templates in plain text in the app data directory. Only save templates you trust. Enter private values at replay time, and stop any live audio or video sharing first. Opensky keeps recognized workflow requests from the bar and local Whisper out of model conversations. Sensitive steps still require approval even if you have reduced prompts for model actions.

[Learning a workflow](docs/commands.md#learn-a-workflow) is opt-in and starts from the bar. It closes live sharing. Ordinary AI requests during learning can still send their usual content to the chosen service. The draft holds only the name you gave it and supported action templates in memory. No listener records your keystrokes. Text and click targets become inputs. The draft excludes screenshots, positions, labels, requests and model replies. Review and correction stay local even if you remove the command prefix. Check any literal labels you add before saving. Stop discards the draft.

Workflows with explicit control states use versioned templates. Existing lists keep their literal labels. A missing or ambiguous state stops a required check. A failed check cannot undo steps already completed.

Opensky can read names, roles, locations and local identifiers for supported controls in the foreground window. On Mac and Windows it can also check visible controls in a background window on the shared display during a request. These checks use macOS Accessibility, Windows UI Automation or Linux AT-SPI on X11. They exclude editable values and password fields. They run during requests, never as a continuous background scan. Opensky drops the map when you stop or finish a task.

On a Mac, the local Accessibility worker gets the bounds of Opensky’s visible windows before each point check so it can skip its own windows. On Windows, the local helper can compare the outside and visible edges of a maximized window. These measurements stay on the computer and aren’t saved.

Pointing and workflow steps that name a control can search beyond the usual list. The search still has a time limit and visits at most 256 nodes on Mac and X11 or 512 on Windows. Reaching a limit with work left makes the local result unusable. Only the request to search further goes to the helper. Opensky matches the words locally.

For a checkbox, switch, radio button, tab or expandable menu item, Opensky can keep one additional yes or no answer in memory. On Mac it accepts only a boolean or a numeric zero or one from these controls. The answer stays local, including when **Share button names** is on. It isn’t logged or saved. A screenshot can still show the control’s state.

With each picture for a request, and again before it types, Opensky also asks the system which control has the keyboard. It keeps only a random or hashed identifier and a position, for any kind of control including a password field. This check never asks for the control’s name or text. The answer stays in memory on your computer and isn’t logged or sent.

On Windows, a read-only helper starts when the bar opens. It answers keyboard focus questions and can separately recheck a supported control at a given point in the foreground window. Each recheck reads the current window and control again. The helper can’t press a button. It looks only when asked and can stay ready between requests. Pending focus checks are cancelled when their request ends. The helper exits on **Stop**, when Opensky quits or after 10 minutes without work.

With multiple Windows displays, the first action after the helper closes can wait up to 4.8 seconds for it to start. Its startup reply contains no window information. Opensky then asks for the current focus and checks the selected display. **Stop** cancels the wait. A timeout or an ambiguous window prevents input.

An explicit search by name on Windows can take longer than a quick scan. A separate read-only helper can stay ready during the task so each check sees a fresh list without restarting PowerShell. It gets no search text. It stops on cancellation, at the end of the task or after 30 seconds without work. A timed-out or incomplete search never establishes that a name is unique.

**Which screen is shared.** On Mac and Windows the main display is the default. When several are connected, **Settings → More → Screen to share until you quit** picks one for pictures, recordings, live video and control checks. The choice stays in memory. Changing it ends the session and discards outstanding capture requests. Focus and pointer movement never select a different screen. If the selected display is removed or cannot be identified, Opensky won’t substitute another display. Your AI can see everything visible on the selected display, including unrelated windows and notifications.

**One window only** is optional and off by default. Enabling it ends the current session. The app saves one boolean. The selected window, process identity, accessibility tokens and geometry stay in memory. To choose a window, focus it, open the bar with its shortcut and type `use this window`. Opensky requests only native window sources, without icons or thumbnails. It checks the foreground target on both sides of each capture and checks the video track type. Titles never select a source. A full-screen crop is never a substitute. Stop and quitting clear the grant. Disable the restriction explicitly in Settings to resume display sharing.

On Mac, a unique onscreen window must match the active process and accessibility frame. Windows uses a foreground handle and UI Automation identity. X11 needs the active X window and its accessibility identity at 100% display scale. Wayland is unsupported. Use typed requests. This mode blocks voice sessions, learning a workflow, browser commands other than closing, recording, copying, wheel input and global shortcuts. It permits direct activation of a verified button and checks foreground identity before keyboard input. A window can still display private data or navigate within the same app. Apps can react to input by opening other windows. The operating system can change focus between a check and a key event. This feature limits the view and eligible targets, and does not isolate the app from your system.

**Check my computer** runs only from the bar. It discards the test frame locally and skips screen capture while restricted to a window. It reads permission flags, local speech readiness, display geometry, pointer position and focus availability. The bar gets fixed descriptions, dimensions and scale. This check never records audio, sends clicks, types or contacts an AI service. Local speech readiness can start your configured local speech server.

**Checking an action** compares existing task frames in memory. A scroll needs matching content moving near the target in the requested direction. A field change is evidence of a visible edit, never a comparison with the value of a password or other field. A long jump, a blank pane or an app that hides edits can cause a pause. No extra screen capture is required for direct built-in scroll commands.

For [numbered navigation](docs/commands.md#choose-a-control-by-number), Opensky holds the selected window's control references locally between commands for up to 20 seconds. The overlay receives only badge positions. A numbered click requires local review, including a screen preview, and consumes the list. Stop clears the list. Number commands recognized from typed input or local Whisper do not send the selection or preview to a model. This also applies when you retry a cancelled or expired selection.

**Settings → More → Share button names** is off by default. Turning it on adds up to 48 control names, roles, center points and temporary references to supported model requests. Screen readers may see labels you can’t see in the app, including private text. Filtering can miss sensitive names. Treat the active connection and any upstream model provider as recipients. Changing the connection resets this option. The switch does not control text already visible in screenshots, audio, or previous requests.

Each list gets a new random prefix. The system’s window and control identifiers stay on your computer. Your AI can use one reference for a single click, subject to the usual approvals. Stop, a new view or using that view invalidates the list. Close-ups include no references. Opensky checks the exact control again before sending input. If it can’t confirm the target or activate a referenced button directly, it pauses without trying a coordinate click.

### When Opensky asks first

**Only when it matters** is the default for new setups. Opensky asks before a step that could pay, order, send, post, share, delete, move, record, run a command, install something or accept terms. It doesn’t ask for other clicks, typing or shortcuts. An earlier version also had a level called “Clicks and typing”. That level is gone, and anyone who had it now has this one. Version 0.8.0 saved **Every click and keystroke** for everyone, so 0.9.1 moves it to this level once, and a message in the bar says so. If you choose it again, it stays. **Never** isn’t changed.

Opensky decides on this computer, using:

- the name of the button or link, in 15 languages
- the app in front. Return runs a command in a terminal and sends a message in a chat app
- the key, such as Delete in File Explorer or Command + Delete

A model must also say what each step causes. If any step omits that information or names an unknown effect, Opensky rejects the whole group before acting. A declared effect can only add a question. Opensky still checks the app and the control independently.

**This can still miss something.** A page can give a button a harmless name, or draw one Opensky can’t read. If it can’t read the button, a model that was tricked by the page could call the click harmless. **Every click and keystroke** asks before each click, text entry, recording, copied screen region and most shortcuts. Use it for anything sensitive. **Never** turns the questions off. A misread request or malicious page could then trigger an action you didn’t intend.

A question shows the action, the app, and the exact text with hidden characters made visible. It never shows the model’s description of its own plan. You can’t allow long text until you scroll to its end. Clicks in the first 400 ms are ignored, and no answer within 24 seconds means no.

While voice is on, you can say **Allow** or the other button. Speech is recognized on this computer, even with a live model, and nothing said during a question reaches the AI. Only the whole word counts, and only if you say it after the question appears. **A video or another person could say it too**, so paying, deleting, running a command and clicking something Opensky can’t read need a click or <kbd>⌘</kbd> <kbd>⇧</kbd> <kbd>Return</kbd> (<kbd>Ctrl</kbd> <kbd>Shift</kbd> <kbd>Enter</kbd>).

Numbered selections and sensitive workflow steps ask at every level. Checks for target changes, your own input, repeated actions and cancellation also run at every level. Switching to another connection changes **Never** back to **Only when it matters**. Model replies and tool results can’t change this setting. Built-in commands that you say or type yourself run without a question.

On Mac, Windows and X11, Opensky checks which window has keyboard focus before a typing or shortcut step and again before sending input. A missing or different window pauses the step, even if the screen looks the same. While the keyboard moves between two apps, Windows can name no window for a few milliseconds, or the taskbar. Opensky then looks again for up to 0.4 seconds and sends nothing meanwhile. A step that already has a window continues only in that one. The window identifier stays on your computer. A previous click can select a window for the next step. Focus can still change after a check, so stay at the keyboard.

On X11, Opensky checks keyboard focus before each character and after the last. A key already sent can still reach a newly focused window. The local AT-SPI check counts each control once and ignores inactive, stale or minimized controls. Conflicting focus reports or an incomplete search cause Opensky to compare the whole window or screen. No field contents are read.

Text and most shortcuts are also compared with the picture the decision was based on:

- **The app says which control has the keyboard.** It must be the same control in the same place, and its part of the screen must look the same. If the app names only the window at first, Opensky asks twice more within a quarter of a second, and still counts anything you did meanwhile. Changes elsewhere, such as a video, a clock or a list of suggestions, don’t pause the step.
- **The app doesn’t say**, names something as large as a whole page or as small as a cursor, or the answer came late and you did something meanwhile. The whole window must look the same.
- **You clicked something or pressed a key since that picture.** Some apps reuse one text box for every conversation, so the whole window must look the same. Opensky counts mouse and key presses for this and doesn’t record which or where. Clicking **Allow** or pressing its shortcut doesn’t count. On Linux, Opensky can’t count them and always compares the whole window.
- **You click something or press a key right after Opensky’s own input, or click while it types.** Opensky doesn’t send the rest until it has looked at the screen again, or it pauses. A page that moves to another box by itself, such as the next digit of a code, is followed.
- **The window isn’t known either**, as on Wayland. The whole screen must look the same.

Right after you answer a question, the bar can still be in the picture. If something looks different then, Opensky looks again for up to 0.4 seconds, and stops if it stays different. After its own input, Opensky waits briefly for the screen to settle and compares the next step with that. If it doesn’t settle, the last picture counts. A few changed pixels are ignored, so that a blinking cursor doesn’t pause a step. One changed letter can be missed for the same reason. Tab, the arrow keys, Escape and a few browser shortcuts get only the window check.

On Mac and Windows, moving your mouse doesn’t pause Opensky. While you type, a voice request can keep reading or pointing. When the keyboard is on another display, Opensky looks for the window at the center of the shared screen. For side-by-side windows it can check a visible button outside the window you’re typing in. It rechecks the window, the button and the picture before asking the system to press the button directly. The normal approval rules still apply. If it can’t verify a background button, it pauses without sending a mouse click. An app may itself open a window or change focus in response. Opening the bar pauses work. **Stop** and <kbd>Esc</kbd> end the session.

For a foreground click, Opensky checks that the target looks the same, then sends the click to that exact place. If the app named the button or link, Opensky also asks whether it’s still the same one, and stops if it isn’t or if the app doesn’t answer. On Windows the helper can take too long to start. Only then, and only for a control without a known state, Opensky can rely on the picture if the button’s window still has the keyboard. If Opensky can’t tell which window has the keyboard, it stops. [How it shares the mouse](docs/commands.md#your-mouse-and-opensky)

When a control reported a state, Opensky checks it again before a click and checks the expected result after a single left click. If the control disappears, moves, stops answering or reports an unexpected result, the remaining steps are skipped. Opensky never retries the click. After launching a known Mac app or a Windows program with a fixed executable, Opensky also checks the app in front before continuing. That check uses the app’s file name, which can’t distinguish documents in the same app.

For a request such as “point to the pause button”, Opensky can check for an exact English text match in a frame it has already shared. The text reader runs locally with bundled files. A match can reposition a visual label. It cannot trigger a click. Treat the marker as a suggestion, especially on a changing screen.

Opening Settings or pressing **Stop** ends sharing. The Google connection keeps its session resumption handle in memory. Read [Google’s data-use terms](https://ai.google.dev/gemini-api/terms) before sharing sensitive content, especially on the free tier.

During the voice trial in setup, leaving the step, closing setup or pressing **Stop** cancels any pending request to start listening. The local speech service may finish loading. A late request from the trial can’t start a normal session.

### When Opensky starts

On Mac and Windows, opening the bar turns on the microphone when speech is turned into text on your computer and you’ve already allowed the microphone. Hiding the bar turns it off. Your computer shows its own microphone sign while it’s on. Turn this off under **Settings → Voice → Start listening when Opensky opens**. If you set up an earlier version and it was off there, it stays off.

**A live conversation doesn’t start by itself,** because it sends your voice and your selected screen to that company. Neither does ChatGPT when it hears you directly. You can turn it on in the same place. Switching to another AI turns it off again.

**Settings → Open at login** is also optional. It registers an XDG autostart entry on Linux, a login item on macOS or a Run entry on Windows, depending on your system. Opensky then starts in the tray without showing the bar. A login start never turns on the microphone or screen sharing, even when **Start listening when Opensky opens** is on; voice only starts after you open the bar. Opensky records no separate copy of this setting, so **Quit Opensky** leaves the OS entry in place until you turn the option off.

## What setup downloads

Both downloads start only when you choose that AI in setup. Opensky checks the size and a digest built into the app before using a file, resumes after a lost connection and deletes anything that doesn’t match.

- **ChatGPT.** If Codex isn’t installed, Opensky downloads one pinned version from the npm registry. It checks the archive’s SHA-512 digest and extracts only Codex and its desktop tool host (`codex-code-mode-host`) to its data folder. It runs no install scripts. Choosing ChatGPT in setup can repair a missing helper. An existing complete CLI installation needs no download.
- **Private on this computer.** The Qwen3-VL 2B model, 1.9 GB, from a Hugging Face repository owned by Qwen.

**An API key is checked before it’s saved.** Opensky makes one request to the service the key belongs to. For most services it reads the model or account information. TrustedRouter shows its models to anyone, so Opensky sends it the word “Hi” instead, which can cost a fraction of a cent. If you pick the service yourself because the key could belong to several, only that one receives it.

## Dependency checks

From a reviewed checkout, run `node scripts/check-lockfile.js`, `npm ci --ignore-scripts` and `npm run audit:deps`. [CI](.github/workflows/ci.yml) runs these checks on macOS, Windows and Linux for pull requests and pushes to `main`. Before installation, the [lockfile check](scripts/check-lockfile.js) checks registry tarball URLs, SHA-512 metadata and declared install hooks. The install skips lifecycle scripts. Later build and test commands still execute code from the checkout and its dependencies.

The audit inspects installed dependencies, runs [npm audit](https://docs.npmjs.com/cli/v11/commands/npm-audit/) including build tools and verifies registry signatures and available attestations. A moderate or higher advisory fails the check. Use `npm audit --omit=dev` to see production packages separately. Electron itself is a development dependency, so check both.

Opensky uses NSIS and ZIP for Windows. The packaging tool also declares a peer for Squirrel.Windows, which brings in an older copy of [glob](https://github.com/advisories/GHSA-c6wh-w8c3-cv3g). The project [npm configuration](.npmrc) disables automatic peer installation. `npm ls --all` reports that missing Squirrel peer. The [dependency check](scripts/check-dependencies.js) allows that specific omission and fails on other dependency problems. The [packaging check](scripts/verify-package.js) also rejects build tools such as `glob` in the desktop app.

These checks cover known npm advisories and package integrity. They cannot establish that all code is safe. They do not audit external model servers, downloaded weights or services you connect to Opensky.

## Mac permissions

macOS ties each permission to an app’s ID and signature. Release builds share both, so an update keeps its permissions. A build from source used to have the same ID with another signature. System Settings could then show Opensky switched on while macOS refused it. `npm run pack` now builds **Opensky Dev** with its own ID.

To repair an old entry, Opensky runs Apple’s `tccutil reset` when you press the button for a permission that’s off. It does this at most once per permission each time it runs, only in an installed app and only for its own ID. This removes Opensky’s entry. It never grants access. You still decide in the macOS window or in System Settings.

## Update checks

The installed app asks GitHub for public releases shortly after it starts and every 24 hours while it runs. The request contains no commands, settings, API keys, screenshots or audio. GitHub receives your IP address. Before the first check, a message in the bar names GitHub and offers **Keep on** or **Turn off**. Nothing is sent until that message has been on your screen. If you don’t answer, updates stay on. If you turned checks off in an earlier version, they stay off. Change it under **Settings → More → Updates → Update automatically**.

When there’s a new version, Opensky downloads it in the background without asking. It installs when you quit Opensky or press **Restart**, and never restarts by itself. If you turn updates off after a download, that version can still install when you quit on a Mac. A copy that can’t replace itself, such as the Windows ZIP or the Linux archive, only shows a link. **Check for updates** works either way and asks before it downloads.

The updater checks the file against the SHA-512 digest in the release metadata. Mac updates also require a valid app signature, and Windows updates one from the same publisher. The Linux AppImage and its digest come from the same GitHub release, so this check alone cannot protect against a compromised release account.

## Where keys and settings live

- Opensky ships without provider keys. It encrypts saved keys with Electron’s `safeStorage`. On Linux, it won’t save a key if the only available backend is `basic_text`. You can also use [environment variables](README.md#choose-a-connection).
- On startup, Opensky keeps its provider credentials in the main process and removes variables ending in `_API_KEY` from the environment it passes to other apps. This leaves your shell unchanged. If an app needs its own key, launch it separately.
- Both OpenRouter connections use the same key. Removing it affects both. TrustedRouter, Vercel AI Gateway, DeepSeek, Google and OpenAI each have their own key.
- Opensky also stores how far you got in setup, your shortcut, where its icon appears and whether voice is on.
- Opensky stores custom instructions and connection preferences in plain text in Electron’s user data directory. Keep secrets out of custom instructions.
- To save settings, Opensky creates a temporary file named `preferences.json.<random ID>` in that directory with the same key encryption and owner-only file mode. It replaces `preferences.json` only after closing the new file. A failed save removes the temporary file. An abrupt process exit can leave a temporary copy behind.

## Linux permissions

On GNOME with Wayland, Opensky uses the desktop portal. GNOME asks first and shows an indicator while sharing is on. Stop ends the sharing session, and only a new command or voice session starts another.

When the packaged app needs to restart on X11 from a mounted AppImage, it starts the outer AppImage directly with its original arguments, environment and the X11 switch before it exits. This happens before loading a saved session. The outer path must be absolute and the running executable must be in the AppImage directory. There is no shell, permission request or automatic fallback on launch failure.

If you let GNOME remember the choice, Opensky saves the restore token in its settings folder, readable only by your user. It needs keyboard and pointer access and one usable screen. If GNOME returns only part of that access, Opensky removes the matching saved choice and waits for your next request. If the file can’t be removed, Opensky ignores it until you save a new choice or quit. Cancelling the dialog leaves your saved choice alone. GNOME can replace a valid token as you press Stop. Saving the replacement does not restart sharing.

Before clicking, Opensky checks the pointer position reported by GNOME. Skipping a move when the pointer is already there never extends the lifetime of that reading.

The GNOME helper checks the configured and most recently used input sources locally. If the active layout is unknown, the helper stops before layout-dependent input. It checks again after preparing the clipboard and before sending the paste shortcut. To paste text your keyboard layout can’t type, Opensky briefly puts it on the clipboard, then restores what was there unless you copied something new.

On Hyprland, `grim` can capture a display without a portal prompt. Input tools run as the current user. Never start Opensky as root or disable the Chromium sandbox to fix a launch failure.

When Opensky brings back a bar it hid on Hyprland, it asks the local compositor which window has focus. It compares the process ID and window address for that handoff, discards titles and keeps the identifiers out of files, logs and AI requests.

The [niri and Sway experiment](docs/linux.md#niri-and-sway) accepts four commands directly from the bar and disables voice and model requests. If session detection fails, Opensky exits before loading saved listening preferences. Keyboard commands are disabled because a focus change can redirect keystrokes. Compositor replies can include window titles. Opensky checks focus locally and retains only the window and process IDs and output name. Scrolling goes to the pointer, which can be over another window. `screenshot` uses `grim` without a portal prompt and `wl-copy` to replace the clipboard. Clipboard history tools may keep the image.

See the [MIT license](LICENSE) for warranty terms.
