// ========================================================
// FILE: enemys/wolf.js
// ========================================================

// ... (Giữ nguyên phần khởi tạo ảnh)
const spriteIdle   = new Image(); spriteIdle.src   = 'enemys/assets/wolf/rat-idle.png';
const spriteRun    = new Image(); spriteRun.src    = 'enemys/assets/wolf/rat-run.png';
const spriteAttack = new Image(); spriteAttack.src = 'enemys/assets/wolf/rat-attack.png';
const spriteHurt   = new Image(); spriteHurt.src   = 'enemys/assets/wolf/rat-hurt.png';
const spriteDeath  = new Image(); spriteDeath.src  = 'enemys/assets/wolf/rat-death.png';

if (typeof assetLoaded === 'function') {
    [spriteIdle, spriteRun, spriteAttack, spriteHurt, spriteDeath].forEach(img => img.onload = assetLoaded);
}

class Wolf {
    constructor(x, y, minX, maxX) {
        this.x = x; this.minX = minX; this.maxX = maxX;
        this.y = ((maxX - minX) > 200) ? y - 30 : y - 16;
        this.w = 64; this.h = 64;
        this.speed = 1.1; this.dir = 1;
        this.hp = 60; this.maxHp = 60;
        this.alive = true; this.hitFlash = 0;
        this.attackInterval = 1000; this.attackRange = -1;
        this.isWaiting = false; this.waitUntil = 0;
        this.state = 'run'; this.frameX = 0;
        this.frameTimer = 0; this.frameSpeed = 8;
        
        // BIẾN MỚI: Chỉ gây dame 1 lần mỗi cú vung đòn
        this.hasDealtDamage = false; 
    }

    changeState(newState) {
        if (this.state !== newState) {
            this.state = newState;
            this.frameX = 0;
            this.frameTimer = 0;
            this.hasDealtDamage = false; // Reset khi đổi trạng thái
        }
    }

    update(player) {
        if (this.hitFlash > 0) this.hitFlash--;
        if (!this.alive) { this.changeState('death'); this.updateAnimation(); return null; }
        if (this.hitFlash > 0) { this.changeState('hurt'); this.updateAnimation(); return null; }

        const currentTime = Date.now();

        if (this.isWaiting) {
            this.changeState('idle'); this.updateAnimation();
            if (currentTime >= this.waitUntil) this.isWaiting = false;
            return null;
        }

        // --- XỬ LÝ ATTACK DỰA TRÊN FRAME ---
        if (this.state === 'attack') {
            this.updateAnimation();
            
            // Frame số 2 là lúc Sói vung đòn mạnh nhất
            if (this.frameX === 2 && !this.hasDealtDamage) {
                const attackBox = { x: this.dir > 0 ? this.x + (this.w / 2) : this.x - this.attackRange, y: this.y, w: (this.w / 2) + this.attackRange, h: this.h };
                if (rectsOverlap(player, attackBox) && player.hp > 0) {
                    player.hp -= 20;
                    player.invuln = 45; 
                    player.vx = (player.x < this.x ? -1 : 1) * 5; 
                    player.vy = -4;
                    this.hasDealtDamage = true; // Đánh dấu đã gây dame
                }
            }

            if (this.frameX >= 5) {
                this.isWaiting = true;
                this.waitUntil = currentTime + this.attackInterval;
            }
            return "Bị tấn công! -20 HP";
        }

        // Nếu chưa tấn công thì kiểm tra điều kiện để bắt đầu
        const attackBox = { x: this.dir > 0 ? this.x + (this.w / 2) : this.x - this.attackRange, y: this.y, w: (this.w / 2) + this.attackRange, h: this.h };
        if (rectsOverlap(player, attackBox) && player.hp > 0) {
            this.changeState('attack');
        } else {
            this.changeState('run');
            this.x += this.speed * this.dir;
            if (this.x < this.minX) { this.x = this.minX; this.dir = 1; }
            else if (this.x + this.w > this.maxX) { this.x = this.maxX - this.w; this.dir = -1; }
        }

        this.updateAnimation();
        return null;
    }

    updateAnimation() {
        // ... (Giữ nguyên phần cũ)
        const stateFrames = { idle: 4, hurt: 2, death: 6, run: 6, attack: 6 };
        const maxFrames = stateFrames[this.state] || 6;
        this.frameTimer++;
        if (this.frameTimer >= this.frameSpeed) {
            this.frameTimer = 0;
            if (this.state === 'death' || this.state === 'attack') {
                if (this.frameX < maxFrames - 1) this.frameX++;
            } else {
                this.frameX = (this.frameX + 1) % maxFrames;
            }
        }
    }

    draw(ctx) {
        // ... (Giữ nguyên phần cũ)
        ctx.save(); ctx.imageSmoothingEnabled = false; 
        const imgs = { idle: spriteIdle, run: spriteRun, attack: spriteAttack, hurt: spriteHurt, death: spriteDeath };
        const currentImg = imgs[this.state] || spriteRun;

        if (this.dir === -1) {
            ctx.translate(this.x + this.w, this.y); ctx.scale(-1, 1);
            ctx.drawImage(currentImg, this.frameX * 32, 0, 32, 32, 0, 0, this.w, this.h);
        } else {
            ctx.drawImage(currentImg, this.frameX * 32, 0, 32, 32, this.x, this.y, this.w, this.h);
        }
        ctx.restore();
    }

    reset() {
        this.hp = this.maxHp; this.alive = true; this.hitFlash = 0;
        this.isWaiting = false; this.waitUntil = 0; this.dir = 1;
        this.changeState('run');
    }
}