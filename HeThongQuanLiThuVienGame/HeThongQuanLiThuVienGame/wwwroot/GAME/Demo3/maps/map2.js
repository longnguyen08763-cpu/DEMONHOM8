// ========================================================
// FILE: maps/map2.js (BOSS ARENA)
// ========================================================

const map2SpriteSheet = new Image(); map2SpriteSheet.src = 'maps/field.png'; 
const map2BgImage = new Image(); map2BgImage.src = 'maps/background2.png';

const MAP2_ATLAS = { FIELD_FLOOR: { sx: 14, sy: 15, sw: 26, sh: 13 } };
const map2Platforms = [{ x: 0, y: 400, w: 806, h: 13, type: 'FIELD_FLOOR' }];
const map2Particles = [];
for (let i = 0; i < 40; i++) {
    map2Particles.push({ x: Math.random() * 800, y: Math.random() * 450, r: Math.random() * 1.8 + 0.5, speed: Math.random() * 0.3 + 0.05, drift: Math.random() * 0.6 - 0.3, alpha: Math.random() * 0.5 + 0.2 });
}

const map2Transition = {
    alpha: 0, active: false, speed: 0.02,
    play: function() { this.alpha = 1; this.active = true; },
    update: function() { if (!this.active) return; this.alpha -= this.speed; if (this.alpha <= 0) { this.alpha = 0; this.active = false; } },
    draw: function(ctx, W, H) { if (!this.active) return; ctx.save(); ctx.globalAlpha = this.alpha; ctx.fillStyle = '#000000'; ctx.fillRect(0, 0, W, H); ctx.restore(); }
};

const map2 = {
    platforms: map2Platforms,
    particles: map2Particles,
    enemies: [],
    onEnter: function() { map2Transition.play(); this.reset(); },
    reset: function() { this.enemies = [new Boss(500, 400, 0, 800)]; },
    updateEnemies: function(player) {
        for (const b of this.enemies) {
            if (player.attackTimer > 0 && b.alive) {
                const reach = 50;
                const hitBox = { x: player.facing > 0 ? player.x + player.w : player.x - reach, y: player.y, w: reach, h: player.h };
                if (rectsOverlap(hitBox, b) && b.hitFlash <= 0) {
                    b.hp -= 10; b.hitFlash = 10;
                    if (b.hp <= 0) b.alive = false;
                }
            }
            b.update(player);
        }
    },
    drawEnemies: function(ctx) { for (const b of this.enemies) { b.draw(ctx); } },
    update: function(W, H, player) {
        for (const pt of this.particles) {
            pt.y -= pt.speed; pt.x += pt.drift * 0.2;
            if (pt.y < -5) pt.y = H + 5; if (pt.x < -5) pt.x = W + 5; if (pt.x > W + 5) pt.x = -5;
        }
        map2Transition.update();
        this.updateEnemies(player);
    },
    draw: function(ctx, W, H) {
        ctx.imageSmoothingEnabled = false;
        if (map2BgImage.complete) ctx.drawImage(map2BgImage, 0, 0, W, H);
        else { ctx.fillStyle = '#0a0c14'; ctx.fillRect(0, 0, W, H); }
        for (const pt of this.particles) { ctx.beginPath(); ctx.arc(pt.x, pt.y, pt.r, 0, Math.PI * 2); ctx.fillStyle = `rgba(150,190,255,${pt.alpha})`; ctx.fill(); }
        for (const p of this.platforms) {
            const sprite = MAP2_ATLAS[p.type];
            for (let drawX = p.x; drawX < p.x + p.w; drawX += sprite.sw) { ctx.drawImage(map2SpriteSheet, sprite.sx, sprite.sy, sprite.sw, sprite.sh, Math.round(drawX), Math.round(p.y), sprite.sw, sprite.sh); }
        }
        this.drawEnemies(ctx);
        map2Transition.draw(ctx, W, H);
    }
};

if (typeof assetLoaded === 'function') {
    [map2SpriteSheet, map2BgImage].forEach(img => img.onload = assetLoaded);
}