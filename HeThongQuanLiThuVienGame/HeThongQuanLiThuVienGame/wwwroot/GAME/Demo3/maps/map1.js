// ========================================================
// FILE: maps/map1.js
// ========================================================

// 1. Tải ảnh môi trường và ẢNH NỀN PIXEL mới cho Map 1
const map1SpriteSheet = new Image();
map1SpriteSheet.src = 'maps/field.png'; 

const map1BgImage = new Image();
map1BgImage.src = 'maps/background.png';

// 2. Định nghĩa tọa độ
const MAP1_ATLAS = {
    FIELD_FLOOR:    { sx: 0, sy: 0, sw: 26, sh: 19 },
    FIELD_PLATFORM: { sx: 14, sy: 15, sw: 27, sh: 16 }
};

// 3. Mảng địa hình
const map1Platforms = [
    { x: 0, y: 400, w: 806, h: MAP1_ATLAS.FIELD_FLOOR.sh, type: 'FIELD_FLOOR' },
    { x: 120, y: 300, w: 130, h: MAP1_ATLAS.FIELD_PLATFORM.sh, type: 'FIELD_PLATFORM' },
    { x: 340, y: 230, w: 156, h: MAP1_ATLAS.FIELD_PLATFORM.sh, type: 'FIELD_PLATFORM' },
    { x: 560, y: 300, w: 130, h: MAP1_ATLAS.FIELD_PLATFORM.sh, type: 'FIELD_PLATFORM' },
    { x: 60, y: 170, w: 104, h: MAP1_ATLAS.FIELD_PLATFORM.sh, type: 'FIELD_PLATFORM' },
];

// 4. Hệ thống hiệu ứng hạt đom đóm
const map1Particles = [];
for (let i = 0; i < 40; i++) {
    map1Particles.push({
        x: Math.random() * 800, 
        y: Math.random() * 450,
        r: Math.random() * 1.8 + 0.5,
        speed: Math.random() * 0.3 + 0.05,
        drift: Math.random() * 0.6 - 0.3,
        alpha: Math.random() * 0.5 + 0.2
    });
}

// 5. Đối tượng quản lý Map 1
const map1 = {
    platforms: map1Platforms,
    particles: map1Particles,
    _transitioning: false,

    // --- HÀM RESET MỚI THÊM VÀO ---
    reset: function() {
        this._transitioning = false;
        console.log("Map 1 đã reset trạng thái chuyển cảnh");
    },

    enemyData: [
        { x: 420, y: 184, minX: 350, maxX: 480, offsetY: -16 },
        { x: 600, y: 250, minX: 560, maxX: 670, offsetY: -30 }
    ],

    update: function(W, H, player, nextMapCallback) {
        for (const pt of this.particles) {
            pt.y -= pt.speed; 
            pt.x += pt.drift * 0.2;
            if (pt.y < -5) pt.y = H + 5;
            if (pt.x < -5) pt.x = W + 5;
            if (pt.x > W + 5) pt.x = -5;
        }

        if (!this._transitioning && player && (player.x + player.w) >= W) {
            this._transitioning = true;
            if (typeof nextMapCallback === 'function') {
                nextMapCallback();
            }
        }
    },

    draw: function(ctx, W, H) {
        ctx.imageSmoothingEnabled = false;

        if (map1BgImage.complete) {
            ctx.drawImage(map1BgImage, 0, 0, W, H);
        } else {
            ctx.fillStyle = '#10131f'; 
            ctx.fillRect(0, 0, W, H);
        }

        for (const pt of this.particles) {
            ctx.beginPath(); 
            ctx.arc(pt.x, pt.y, pt.r, 0, Math.PI * 2);
            ctx.fillStyle = `rgba(150,190,255,${pt.alpha})`; 
            ctx.fill();
        }

        for (const p of this.platforms) {
            const sprite = MAP1_ATLAS[p.type];
            
            if (sprite) {
                const tileW = sprite.sw;
                const tileH = sprite.sh;

                for (let drawX = p.x; drawX < p.x + p.w; drawX += tileW) {
                    const currentW = Math.min(tileW, (p.x + p.w) - drawX);
                    ctx.drawImage(
                        map1SpriteSheet,
                        sprite.sx, sprite.sy,
                        currentW, tileH,
                        Math.round(drawX), Math.round(p.y),
                        currentW, tileH
                    );
                }
            } else {
                ctx.fillStyle = '#1c2230';
                ctx.fillRect(p.x, p.y, p.w, p.h);
            }
        }
    }
};

// 6. Đồng bộ tải ảnh
if (typeof assetLoaded === 'function') {
    let loadedCount = 0;
    const checkAllLoaded = () => {
        loadedCount++;
        if (loadedCount === 2) {
            assetLoaded();
        }
    };
    map1SpriteSheet.onload = checkAllLoaded;
    map1BgImage.onload = checkAllLoaded;
}