/**
 * @param strings
 * @param values
 * @return {HTMLElement}
 */
export function html(strings, ...values) {
  let result = "";
  for (let ii=0; ii<strings.length; ii++) {
    result += strings[ii];
    if (values && values[ii] !== undefined) {
      result += escapeHtml(values[ii]);
    }
  }

  const template = document.createElement("template");
  template.innerHTML = result;
  return /** @type {HTMLElement} */ template.content.firstChild;

  function escapeHtml(unsafe) {
    if (!unsafe) {
      return "";
    }
    return unsafe
    .toString()
    .replaceAll(/&/g, "&amp;")
    .replaceAll(/</g, "&lt;")
    .replaceAll(/>/g, "&gt;")
    .replaceAll(/"/g, "&quot;")
    .replaceAll(/'/g, "&#039;");
  }
}