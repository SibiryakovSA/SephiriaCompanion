const cache = new Map();
const waiting = new Map();
const current = new WeakMap();
let session;
export function resetImages(next) {
  if (next !== session) {
    for (const url of cache.values()) URL.revokeObjectURL(url);
    cache.clear();
    waiting.clear();
    session = next;
  } else for (const path of waiting.keys()) window.droiddeck.send(path);
}
export function deliverImage(path, bytes) {
  if (!waiting.has(path)) return;
  const url = URL.createObjectURL(new Blob([bytes], {type:'image/png'}));
  cache.set(path,url);
  for (const show of waiting.get(path)) show(url);
  waiting.delete(path);
}
export function loadImage(element, path, onLoaded = () => {}) {
  if (!/^\/(icon|map)--?\d+\.png$/.test(path)) return;
  const old = current.get(element);
  if (old?.session === session && old.path === path) {
    old.onLoaded = onLoaded;
    if (old.loaded) onLoaded();
    return;
  }
  if (old) waiting.get(old.path)?.delete(old.show);
  const request = {session,path,onLoaded};
  current.set(element,request);
  element.classList.remove('loaded');
  request.show = url => {
    if (current.get(element) !== request) return;
    element.addEventListener('load', () => {
      if (current.get(element) !== request) return;
      request.loaded = true;
      element.classList.add('loaded');
      request.onLoaded();
    }, {once:true});
    element.setAttribute(element.namespaceURI === 'http://www.w3.org/2000/svg' ? 'href':'src',url);
  };
  if (cache.has(path)) return request.show(cache.get(path));
  if (!waiting.has(path)) {
    waiting.set(path,new Set());
    window.droiddeck.send(path);
  }
  waiting.get(path).add(request.show);
}
