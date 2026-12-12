import {
  AmbientLight,
  BoxGeometry,
  CanvasTexture,
  Color,
  DirectionalLight,
  EdgesGeometry,
  Group,
  LineBasicMaterial,
  LineSegments,
  Mesh,
  MeshStandardMaterial,
  PerspectiveCamera,
  PlaneGeometry,
  MeshBasicMaterial,
  Scene,
  SRGBColorSpace,
  Spherical,
  Vector3,
  WebGLRenderer,
  type Material,
} from 'three';
import { OrbitControls } from 'three/addons/controls/OrbitControls.js';
import { textOn } from '../palette';

/** One unit to draw, in the engine's millimetres (x along length, y along width, z up). */
export interface SceneUnit {
  x: number;
  y: number;
  z: number;
  l: number;
  w: number;
  h: number;
  color: string;
  label: string;
}

export interface SceneColors {
  background: string;
  line: string;
  floor: string;
}

const SCALE = 1 / 100; // 1 scene unit = 10 cm
const DROP_MS = 260;

/**
 * Draws one box and its units with three.js. Renders only when something changes (camera, step, theme),
 * so an idle page costs nothing.
 */
export class SceneRenderer {
  private readonly renderer: WebGLRenderer;
  private readonly scene = new Scene();
  private readonly camera = new PerspectiveCamera(40, 1, 0.01, 200);
  private readonly controls: OrbitControls;
  private readonly content = new Group();
  private units: { mesh: Group; restY: number }[] = [];
  private visible = 0;
  private frame = 0;
  private drops: { mesh: Group; from: number; to: number; start: number }[] = [];
  private readonly textures = new Map<string, CanvasTexture>();
  private colors: SceneColors;

  constructor(
    private readonly canvas: HTMLCanvasElement,
    colors: SceneColors,
    private readonly reducedMotion: boolean,
  ) {
    this.colors = colors;
    this.renderer = new WebGLRenderer({ canvas, antialias: true, alpha: false });
    this.renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2));
    this.renderer.outputColorSpace = SRGBColorSpace;

    this.scene.add(new AmbientLight(0xffffff, 1.6));
    const sun = new DirectionalLight(0xffffff, 1.8);
    sun.position.set(3, 6, 4);
    this.scene.add(sun);
    const fill = new DirectionalLight(0xffffff, 0.6);
    fill.position.set(-4, 2, -3);
    this.scene.add(fill);
    this.scene.add(this.content);

    this.controls = new OrbitControls(this.camera, canvas);
    this.controls.enableDamping = false;
    this.controls.enablePan = false;
    this.controls.addEventListener('change', () => this.requestRender());
    this.applyColors();
  }

  setColors(colors: SceneColors) {
    this.colors = colors;
    this.applyColors();
    this.requestRender();
  }

  /** Replaces the box and its units; shows the first `visible` of them. */
  show(inner: { l: number; w: number; h: number }, units: SceneUnit[], visible: number) {
    this.clear();
    const [L, W, H] = [inner.l * SCALE, inner.w * SCALE, inner.h * SCALE];

    // Floor and the box's inner outline.
    const floor = new Mesh(
      new PlaneGeometry(L, W),
      new MeshBasicMaterial({ color: this.colors.floor, transparent: true, opacity: 0.55 }),
    );
    floor.rotation.x = -Math.PI / 2;
    floor.position.y = -0.001;
    this.content.add(floor);
    const outline = new LineSegments(
      new EdgesGeometry(new BoxGeometry(L, H, W)),
      new LineBasicMaterial({ color: this.colors.line }),
    );
    outline.position.y = H / 2;
    outline.userData['outline'] = true;
    this.content.add(outline);

    for (const u of units) {
      const [l, w, h] = [u.l * SCALE, u.w * SCALE, u.h * SCALE];
      const group = new Group();
      const side = new MeshStandardMaterial({ color: u.color, roughness: 0.85, metalness: 0 });
      const top = new MeshStandardMaterial({ map: this.label(u, l / w), roughness: 0.85 });
      // BoxGeometry faces: +x, -x, +y (top), -y, +z, -z.
      const mesh = new Mesh(new BoxGeometry(l * 0.996, h * 0.996, w * 0.996), [side, side, top, side, side, side]);
      group.add(mesh);
      const edges = new LineSegments(
        new EdgesGeometry(mesh.geometry),
        new LineBasicMaterial({ color: this.colors.background, transparent: true, opacity: 0.7 }),
      );
      group.add(edges);

      const restY = (u.z + u.h / 2) * SCALE;
      group.position.set((u.x + u.l / 2) * SCALE - L / 2, restY, (u.y + u.w / 2) * SCALE - W / 2);
      this.content.add(group);
      this.units.push({ mesh: group, restY });
    }

    this.frameCamera(L, W, H);
    this.visible = -1;
    this.setVisible(visible, false);
  }

  /** Shows the first n units. When n grows by one, the new unit drops into place unless motion is reduced. */
  setVisible(n: number, animate: boolean) {
    const previous = this.visible;
    this.visible = n;
    const drop = animate && !this.reducedMotion && n === previous + 1;
    this.units.forEach((u, i) => {
      u.mesh.visible = i < n;
      if (!(drop && i === n - 1)) u.mesh.position.y = u.restY;
    });
    this.drops = [];
    if (drop && n > 0) {
      const u = this.units[n - 1];
      const from = u.restY + 1.2;
      u.mesh.position.y = from;
      this.drops.push({ mesh: u.mesh, from, to: u.restY, start: performance.now() });
    }
    this.requestRender();
  }

  /** Arrow keys turn the view, + and - zoom: the same as dragging, for the keyboard. */
  nudge(key: string): boolean {
    const offset = this.camera.position.clone().sub(this.controls.target);
    const s = new Spherical().setFromVector3(offset);
    const step = Math.PI / 24;
    switch (key) {
      case 'ArrowLeft':
        s.theta -= step;
        break;
      case 'ArrowRight':
        s.theta += step;
        break;
      case 'ArrowUp':
        s.phi = Math.max(0.15, s.phi - step);
        break;
      case 'ArrowDown':
        s.phi = Math.min(Math.PI / 2 - 0.02, s.phi + step);
        break;
      case '+':
      case '=':
        s.radius = Math.max(this.controls.minDistance, s.radius * 0.9);
        break;
      case '-':
        s.radius = Math.min(this.controls.maxDistance, s.radius * 1.1);
        break;
      default:
        return false;
    }
    this.camera.position.copy(new Vector3().setFromSpherical(s).add(this.controls.target));
    this.controls.update();
    return true;
  }

  resize(width: number, height: number) {
    if (width === 0 || height === 0) return;
    this.renderer.setSize(width, height, false);
    this.camera.aspect = width / height;
    this.camera.updateProjectionMatrix();
    this.requestRender();
  }

  dispose() {
    cancelAnimationFrame(this.frame);
    this.clear();
    this.textures.forEach((t) => t.dispose());
    this.controls.dispose();
    this.renderer.dispose();
  }

  private frameCamera(L: number, W: number, H: number) {
    const radius = Math.hypot(L, W, H) / 2;
    const distance = radius / Math.sin((this.camera.fov * Math.PI) / 360) * 1.15;
    this.controls.target.set(0, H / 2, 0);
    const direction = new Vector3(0.9, 0.85, 1.25).normalize();
    this.camera.position.copy(direction.multiplyScalar(distance).add(this.controls.target));
    this.controls.minDistance = radius * 1.1;
    this.controls.maxDistance = distance * 3;
    this.controls.maxPolarAngle = Math.PI / 2 - 0.02;
    this.controls.update();
  }

  private label(u: SceneUnit, aspect: number): CanvasTexture {
    const key = `${u.color}|${u.label}|${aspect.toFixed(2)}`;
    const cached = this.textures.get(key);
    if (cached) return cached;
    const height = 128;
    const width = Math.max(32, Math.min(512, Math.round(height * aspect)));
    const canvas = document.createElement('canvas');
    canvas.width = width;
    canvas.height = height;
    const ctx = canvas.getContext('2d')!;
    ctx.fillStyle = u.color;
    ctx.fillRect(0, 0, width, height);
    const size = Math.min(width, height) * 0.55;
    ctx.font = `600 ${size}px 'JetBrains Mono', monospace`;
    ctx.textAlign = 'center';
    ctx.textBaseline = 'middle';
    ctx.fillStyle = textOn(u.color);
    ctx.fillText(u.label, width / 2, height / 2 + size * 0.05);
    const texture = new CanvasTexture(canvas);
    texture.colorSpace = SRGBColorSpace;
    this.textures.set(key, texture);
    return texture;
  }

  private applyColors() {
    this.scene.background = new Color(this.colors.background);
    this.content.traverse((o) => {
      if (o instanceof LineSegments && o.userData['outline']) {
        (o.material as LineBasicMaterial).color.set(this.colors.line);
      }
    });
  }

  private clear() {
    this.content.traverse((o) => {
      if (o instanceof Mesh || o instanceof LineSegments) {
        o.geometry.dispose();
        const materials: Material[] = Array.isArray(o.material) ? o.material : [o.material];
        materials.forEach((m) => m.dispose());
      }
    });
    this.content.clear();
    this.units = [];
    this.drops = [];
  }

  private requestRender() {
    if (this.frame) return;
    this.frame = requestAnimationFrame((now) => {
      this.frame = 0;
      this.drops = this.drops.filter((d) => {
        const t = Math.min(1, (now - d.start) / DROP_MS);
        d.mesh.position.y = d.from + (d.to - d.from) * (1 - (1 - t) ** 3);
        return t < 1;
      });
      this.renderer.render(this.scene, this.camera);
      if (this.drops.length) this.requestRender();
    });
  }
}
