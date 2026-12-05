// Home page 3D body viewer
import * as THREE from "https://cdn.jsdelivr.net/npm/three@0.160.0/build/three.module.js";
import { GLTFLoader } from "https://cdn.jsdelivr.net/npm/three@0.160.0/examples/jsm/loaders/GLTFLoader.js";
import { OrbitControls } from "https://cdn.jsdelivr.net/npm/three@0.160.0/examples/jsm/controls/OrbitControls.js";

const canvas = document.getElementById("bodyCanvas");

if (canvas) {
    // Height of the model after scaling, used to turn a click point into a body region
    const MODEL_HEIGHT = 3.3;

    // Region bit values must match the BodyRegion enum in C#
    const REGIONS = {
        head: { bit: 1, title: "Head" },
        chest: { bit: 2, title: "Chest" },
        abdomen: { bit: 4, title: "Abdomen" },
        arms: { bit: 8, title: "Arms" },
        legs: { bit: 16, title: "Legs" },
        back: { bit: 32, title: "Back" }
    };

    // Hotspots: a pulsing dot on each region. The positions are estimates.
    // facing is the direction the dot looks to, it is hidden when the model turns away from it
    const HOTSPOTS = [
        { key: "head", p: [0, 1.5, 0.2], facing: [0, 0, 1] },
        { key: "chest", p: [0, 0.78, 0.3], facing: [0, 0, 1] },
        { key: "abdomen", p: [0, 0.33, 0.25], facing: [0, 0, 1] },
        { key: "back", p: [0, 0.7, -0.25], facing: [0, 0, -1] },
        { key: "arms", p: [-1.05, 1.0, 0.05], facing: null },
        { key: "arms", p: [1.05, 1.0, 0.05], facing: null },
        { key: "legs", p: [-0.22, -0.8, 0.2], facing: [0, 0, 1] },
        { key: "legs", p: [0.22, -0.8, 0.2], facing: [0, 0, 1] }
    ];

    // Decide the region from the height fraction (0 feet, 1 head) and the sideways distance
    function regionFromPoint(point) {
        const h = (point.y + MODEL_HEIGHT / 2) / MODEL_HEIGHT;
        const x = Math.abs(point.x);
        

        if (h > 0.86) return "head";
        if (h > 0.55 && x > 0.55) return "arms";
        if (h > 0.71) return point.z < 0 ? "back" : "chest";
        if (h > 0.5) return point.z < 0 ? "back" : "abdomen";
        return "legs";
    }

    const stage = canvas.parentElement;

    // Renderer with a transparent background so the page gradient shows through
    const renderer = new THREE.WebGLRenderer({ canvas: canvas, antialias: true, alpha: true });
    renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2));
    renderer.outputColorSpace = THREE.SRGBColorSpace;

    const scene = new THREE.Scene();
    const camera = new THREE.PerspectiveCamera(35, 1, 0.1, 100);
    camera.position.set(0, 0, 6.3);
    let offsetX = document.documentElement.dir === "rtl" ? 0.22 : -0.22;

    // Lights: soft ambient plus a blue and a teal rim light
    scene.add(new THREE.AmbientLight(0xffffff, 0.8));

    const keyLight = new THREE.DirectionalLight(0xffffff, 1.4);
    keyLight.position.set(2, 3, 4);
    scene.add(keyLight);

    const blueLight = new THREE.PointLight(0x2f80ed, 40, 20);
    blueLight.position.set(-3, 1, 2);
    scene.add(blueLight);

    const tealLight = new THREE.PointLight(0x14b8a6, 40, 20);
    tealLight.position.set(3, -1, -2);
    scene.add(tealLight);

    // Mouse drag rotation, no zoom or pan
    const controls = new OrbitControls(camera, canvas);
    controls.enableZoom = false;
    controls.enablePan = false;
    controls.enableDamping = true;
    controls.minPolarAngle = Math.PI / 2;
    controls.maxPolarAngle = Math.PI / 2;
    controls.autoRotate = true;
    controls.autoRotateSpeed = 1.2;

    // Keep the renderer sized to the canvas itself (the stage has extra padding)
    function resize() {
        const width = canvas.clientWidth;
        const height = canvas.clientHeight;
        renderer.setSize(width, height, false);
        camera.aspect = width / height;
        camera.updateProjectionMatrix();
    }
    window.addEventListener("resize", resize);
    resize();

    // Surface highlight: a transparent copy of the body mesh that colors only the selected region.
    // The shader uses the same rules as regionFromPoint, so the colored part is the part that was clicked.
    const highlightMaterial = new THREE.ShaderMaterial({
        uniforms: {
            uBit: { value: 0 },
            uPulse: { value: 0.5 }
        },
        vertexShader: `
            varying vec3 vWorld;
            void main() {
                vec4 world = modelMatrix * vec4(position, 1.0);
                vWorld = world.xyz;
                gl_Position = projectionMatrix * viewMatrix * world;
            }
        `,
        fragmentShader: `
            uniform float uBit;
            uniform float uPulse;
            varying vec3 vWorld;

            float soft(float v, float edge, float w) {
                return smoothstep(edge - w, edge + w, v);
            }

            float regionWeight(vec3 p, float bit) {
                float h = (p.y + ${(MODEL_HEIGHT / 2).toFixed(2)}) / ${MODEL_HEIGHT.toFixed(2)};
                float x = abs(p.x);
                float headW = soft(h, 0.86, 0.02);
                float armsX = soft(h, 0.55, 0.02) * soft(x, 0.55, 0.05) * (1.0 - headW);
                float rest = (1.0 - headW) * (1.0 - armsX);
                float front = soft(p.z, 0.0, 0.04);
                float chestBand = soft(h, 0.71, 0.02);
                float upper = soft(h, 0.5, 0.02);

                if (bit < 0.5) return 0.0;
                if (bit < 1.5) return headW;
                if (bit < 2.5) return rest * front * chestBand;
                if (bit < 4.5) return rest * front * upper * (1.0 - chestBand);
                if (bit < 8.5) return armsX;
                if (bit < 16.5) return rest * (1.0 - upper);
                return rest * (1.0 - front) * upper;
            }

            void main() {
                float w = regionWeight(vWorld, uBit);
                if (w < 0.01) discard;
                gl_FragColor = vec4(0.06, 0.6, 0.55, uPulse * 0.9 * w);
            }
        `,
        transparent: true,
        depthWrite: false,
        blending: THREE.AdditiveBlending,
        polygonOffset: true,
        polygonOffsetFactor: -2,
        polygonOffsetUnits: -2
    });

    function showHighlight(regionKey) {
        highlightMaterial.uniforms.uBit.value = REGIONS[regionKey].bit;
    }

    function hideHighlight() {
        highlightMaterial.uniforms.uBit.value = 0;
    }

    // Results panel
    const panel = document.getElementById("regionPanel");
    const panelTitle = document.getElementById("regionTitle");
    const panelList = document.getElementById("regionList");
    const panelClose = document.getElementById("regionClose");
    const isArabic = document.documentElement.lang === "ar";
    const sideSign = document.documentElement.dir === "rtl" ? 1 : -1;

    // The region that is open now, used to highlight its hotspots
    let activeRegion = null;

    function addItem(s) {
        const a = document.createElement("a");
        a.className = "hm-panel-item";
        a.href = "/Doctors?specialtyId=" + s.Id;
        const icon = document.createElement("i");
        const iconName = s.Icon ? (s.Icon.indexOf("bi ") === 0 ? s.Icon : "bi " + s.Icon) : "bi bi-heart-pulse";
        icon.className = iconName;
        const text = document.createElement("span");
        text.textContent = isArabic ? s.NameAr : s.Name;
        a.appendChild(icon);
        a.appendChild(text);
        panelList.appendChild(a);
    }

    function addHeading(text) {
        const h = document.createElement("div");
        h.className = "sc-section-title mt-2 mb-1";
        h.textContent = text;
        panelList.appendChild(h);
    }

    function openPanel(regionKey) {
        const region = REGIONS[regionKey];
        const all = window.scSpecialties || [];
        const matched = all.filter(function (s) { return (s.Region & region.bit) !== 0; });
        const general = all.filter(function (s) { return s.Region === 0; });

        panelTitle.textContent = ((window.scText && window.scText[regionKey]) || region.title) + " (" + matched.length + ")";
        panelList.innerHTML = "";
        matched.forEach(addItem);
        if (general.length > 0) {
            addHeading((window.scText && window.scText.general) || "General");
            general.forEach(addItem);
        }
        panel.hidden = false;
        activeRegion = regionKey;
        showHighlight(regionKey);
    }

    panelClose.addEventListener("click", function () {
        panel.hidden = true;
        activeRegion = null;
        hideHighlight();
    });

    // Build the hotspot elements inside the stage
    const hotspots = HOTSPOTS.map(function (h) {
        const el = document.createElement("span");
        el.className = "hm-hotspot";
        el.setAttribute("role", "button");
        el.setAttribute("tabindex", "0");
        el.title = (window.scText && window.scText[h.key]) || REGIONS[h.key].title;
        el.setAttribute("aria-label", (window.scText && window.scText[h.key]) || REGIONS[h.key].title);
        el.addEventListener("click", function () {
            openPanel(h.key);
        });
        stage.appendChild(el);

        return {
            key: h.key,
            el: el,
            pos: new THREE.Vector3(h.p[0], h.p[1], h.p[2]),
            facing: h.facing ? new THREE.Vector3(h.facing[0], h.facing[1], h.facing[2]) : null
        };
    });

    // Move every hotspot to its screen position and hide it when the model turns away
    const tempVector = new THREE.Vector3();
    const cameraDirection = new THREE.Vector3();

    function updateHotspots() {
        camera.updateMatrixWorld();
        cameraDirection.copy(camera.position).normalize();

        hotspots.forEach(function (h) {
            const visible = !h.facing || cameraDirection.dot(h.facing) > 0.3;
            h.el.classList.toggle("is-hidden", !visible);
            if (!visible) return;

            tempVector.copy(h.pos).project(camera);
            h.el.style.left = ((tempVector.x * 0.5 + 0.5) * canvas.clientWidth) + "px";
            h.el.style.top = ((-tempVector.y * 0.5 + 0.5) * canvas.clientHeight) + "px";
            h.el.classList.toggle("is-active", h.key === activeRegion);
        });
    }

    // Load the model, then center it and scale it to fit the view
    let model = null; const loaderEl = document.getElementById("bodyLoader"); const loaderFill = document.getElementById("bodyLoaderFill");
    const loader = new GLTFLoader();
    loader.load(
        "/models/human_body_base_mesh_male.glb",
        function (gltf) {
            model = gltf.scene;

            const box = new THREE.Box3().setFromObject(model);
            const size = box.getSize(new THREE.Vector3());
            const center = box.getCenter(new THREE.Vector3());

            const scale = MODEL_HEIGHT / size.y;
            model.scale.setScalar(scale);
            model.position.sub(center.multiplyScalar(scale));

            // Put a highlight copy on every mesh of the model. The meshes are collected first
            // so the new copies are not visited by the same loop.
            const bodyMeshes = [];
            model.traverse(function (child) {
                if (child.isMesh) bodyMeshes.push(child);
            });
            bodyMeshes.forEach(function (mesh) {
                const copy = new THREE.Mesh(mesh.geometry, highlightMaterial);
                copy.renderOrder = 1;
                mesh.add(copy);
            });

            scene.add(model); if (loaderFill) loaderFill.style.width = "100%"; if (loaderEl) { loaderEl.classList.add("is-done"); setTimeout(function () { loaderEl.remove(); }, 600); }
            
        },
        function (xhr) { if (loaderFill && xhr.lengthComputable) loaderFill.style.width = Math.round((xhr.loaded / xhr.total) * 100) + "%"; },
        function (error) {
            console.error("Could not load the 3D model", error);
        }
    );

    // A click counts only if the pointer barely moved, so dragging does not select
    const raycaster = new THREE.Raycaster();
    const pointer = new THREE.Vector2();
    let downX = 0;
    let downY = 0;

    canvas.addEventListener("pointerdown", function (e) {
        downX = e.clientX;
        downY = e.clientY;
    });

    canvas.addEventListener("pointerup", function (e) {
        if (!model) return;
        if (Math.abs(e.clientX - downX) > 5 || Math.abs(e.clientY - downY) > 5) return;

        const rect = canvas.getBoundingClientRect();
        pointer.x = ((e.clientX - rect.left) / rect.width) * 2 - 1;
        pointer.y = -((e.clientY - rect.top) / rect.height) * 2 + 1;
        raycaster.setFromCamera(pointer, camera);

        const hits = raycaster.intersectObject(model, true);
        if (hits.length === 0) return;

        openPanel(regionFromPoint(hits[0].point));
    });

    function animate(time) {
        requestAnimationFrame(animate);
        controls.update();
        offsetX += ((window.innerWidth <= 991 ? 0 : (panel.hidden ? 0.22 * sideSign : -0.03 * sideSign)) - offsetX) * 0.06;
        camera.setViewOffset(canvas.clientWidth, canvas.clientHeight, offsetX * canvas.clientWidth, 0, canvas.clientWidth, canvas.clientHeight);
        updateHotspots();
        highlightMaterial.uniforms.uPulse.value = 0.45 + Math.sin(time / 300) * 0.15;
        renderer.render(scene, camera);
    }
    animate(0);
}