// The ticket carries no page data. Pass the binding only to our freshly
// opened review tab, once. A worker restart fails closed.
const tickets = new Map();
const reviewURL = chrome.runtime.getURL("review.html");
chrome.action.onClicked.addListener(async (tab) => {
  if (!tab.active || tab.incognito || !Number.isInteger(tab.id)) return;
  let binding = null;
  try {
    const url = new URL(tab.url);
    if (
      url.protocol === "https:" ||
      (url.protocol === "http:" &&
        ["localhost", "127.0.0.1", "[::1]"].includes(url.hostname))
    ) {
      const [injection] = await chrome.scripting.executeScript({
        target: { tabId: tab.id },
        files: ["field.js"],
      });
      if (
        injection.frameId === 0 &&
        injection.documentId &&
        injection.result?.origin === url.origin
      )
        binding = {
          ...injection.result,
          tabId: tab.id,
          windowId: tab.windowId,
          documentId: injection.documentId,
        };
    }
  } catch {
    /* Unsupported page or navigation. Never fall back to another tab. */
  }
  const current = await chrome.tabs.get(tab.id).catch(() => null);
  if (
    !current?.active ||
    current.status !== "complete" ||
    current.url !== tab.url ||
    current.pendingUrl ||
    current.windowId !== tab.windowId ||
    !(await chrome.windows.get(tab.windowId).catch(() => null))?.focused
  )
    return;
  const key = crypto.randomUUID();
  const url = reviewURL + "#" + key;
  // The review can load before tabs.create resolves. Wait for its actual ID
  // before consuming the ticket, even if a duplicate has the same URL.
  const created = chrome.tabs
    .create({ windowId: tab.windowId, url })
    .catch(() => {
      tickets.delete(url);
      return null;
    });
  tickets.set(url, { binding, created });
  setTimeout(() => tickets.delete(url), 20000);
});
chrome.runtime.onMessage.addListener((message, sender, reply) => {
  if (
    message !== "take" ||
    sender.id !== chrome.runtime.id ||
    sender.frameId !== 0 ||
    !sender.tab?.active ||
    !tickets.has(sender.url)
  )
    return;
  const ticket = tickets.get(sender.url);
  ticket.created.then((tab) => {
    if (
      !tab ||
      sender.tab.id !== tab.id ||
      sender.tab.windowId !== tab.windowId ||
      tickets.get(sender.url) !== ticket
    )
      return reply(null);
    tickets.delete(sender.url);
    reply(ticket.binding);
  });
  return true;
});
