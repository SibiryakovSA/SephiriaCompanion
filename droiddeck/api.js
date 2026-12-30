import { currentLanguage } from './i18n.js';
import { deliverImage, resetImages } from './images.js';

const bridge = window.droiddeck;
const decoder = new TextDecoder('utf-8', { fatal: true });

export class CompanionApi {
  constructor() {
    this.parts = new Map();
    bridge.onMessage(line => {
      try { this.receive(line); } catch (error) { this.stopStream(error); }
    });
    bridge.onStatus(status => {
      if (status === 'connected') {
        if (this.opening) bridge.send('subscribe');
        else if (!this.listener && !document.hidden) window.dispatchEvent(new Event('deckConnected'));
      } else if (this.listener || status === 'port_busy') this.stopStream();
    });
  }

  connect() {
    this.stopStream();
    return new Promise((resolve, reject) => {
      this.opening = {resolve, reject};
      this.timer = setTimeout(() => this.stopStream(), 5000);
      bridge.send('subscribe');
    });
  }

  stream(listener) {
    return new Promise((resolve, reject) => {
      this.listener = listener;
      this.fail = reject;
      for (const [channel,data] of this.backlog) listener(channel,data);
      this.backlog = [];
    });
  }

  stopStream(error = new Error('disconnected')) {
    clearTimeout(this.timer);
    this.opening?.reject(error);
    this.fail?.(error);
    this.opening = this.listener = this.fail = null;
    this.backlog = [];
    this.parts.clear();
    this.ready = false;
  }

  receive(line) {
    const [key, a, b, payload] = line.split(' ');
    if (key === 'hello') {
      if (this.opening) {
        clearTimeout(this.timer);
        this.session = a;
        resetImages(a);
        this.ready = true;
        this.opening.resolve();
        this.opening = null;
      } else if (this.ready) {
        if (a !== this.session) return this.stopStream();
        this.listener?.('heartbeat', {});
      }
      return;
    }
    if (!this.ready) return;
    const offset = Number(a), size = Number(b);
    if (!Number.isSafeInteger(size) || size <= 0 || size > 8388608) throw Error('size');
    if (offset === 0) {
      if (this.parts.size >= 8) throw Error('incomplete frames');
      this.parts.set(key, {bytes:new Uint8Array(size), next:0});
    }
    const part = this.parts.get(key);
    if (!part || part.next !== offset || part.bytes.length !== size) throw Error('missing chunk');
    const data = atob(payload);
    if (offset + data.length > size) throw Error('overflow');
    for (let i=0; i<data.length; i++) part.bytes[part.next++] = data.charCodeAt(i);
    if (part.next < size) return;
    this.parts.delete(key);
    if (key.startsWith('/')) return deliverImage(key,part.bytes);
    const value = JSON.parse(decoder.decode(part.bytes));
    if (this.listener) this.listener(key,value);
    else this.backlog.push([key,value]);
  }

  async command(action, values = {}) {
    const id = crypto.randomUUID();
    if (!this.ready || !bridge.send(JSON.stringify({...values, id, action, session:this.session, language:currentLanguage()})))
      throw Error('disconnected');
    return id;
  }
}
