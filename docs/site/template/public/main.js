// Load the diagram widget only on pages that have a diagram. This file is served
// from public/ at the site root, so the widget is one level up, in marbles/.
if (document.querySelector('.trill-marbles')) {
  import(new URL('../marbles/marbles.js', import.meta.url).href);
}
export default {};
