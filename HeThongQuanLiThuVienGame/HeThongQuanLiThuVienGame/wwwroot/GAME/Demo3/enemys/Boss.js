// ========================================================
// FILE: enemys/Boss.js
// ========================================================

// Khởi tạo hình ảnh
const bossIdle    = new Image(); bossIdle.src    = 'enemys/assets/Boss/Idle.png';
const bossRun     = new Image(); bossRun.src     = 'enemys/assets/Boss/Walk.png';
const bossAttack1 = new Image(); bossAttack1.src = 'enemys/assets/Boss/Attack1.png';
const bossAttack2 = new Image(); bossAttack2.src = 'enemys/assets/Boss/Attack2.png'; // Thêm Attack 2
const bossHurt    = new Image(); bossHurt.src    = 'enemys/assets/Boss/Hurt.png';
const bossDeath   = new Image(); bossDeath.src   = 'enemys/assets/Boss/Death.png';

if (typeof assetLoaded === 'function') {
    [bossIdle, bossRun, bossAttack1, bossAttack2, bossHurt, bossDeath].forEach(img => img.onload = assetLoaded);
}

class Boss {
    constructor(x, floorY, minX, maxX) {
        this.x = x; this.minX = minX; this.maxX = maxX;
        this.w = 256; this.h = 256;
        this.frameW = 96; this.frameH = 96;
        this.y = floorY - this.h; 
        this.speed = (1.1 / 3); 
        this.dir = 1;
        this.hp = 400; this.maxHp = 400; 
        
        this.alive = true; this.hitFlash = 0;
        this.attackInterval = 1000; this.attackRange = -20;
        this.isWaiting = false; this.waitUntil = 0;
        
        // Cấu hình biến trạng thái
        this.state = 'run'; 
        this.lastAttack = 2; // Lưu chiêu cuối đã dùng (để luân phiên)
        
        this.frameX = 0; 
        this.frameTimer = 0; this.frameSpeed = 8;
        this.hasDealtDamage = false; 
    }

    changeState(newState) {
        if (this.state !== newState) { 
            this.state = newState; 
            this.frameX = 0; 
            this.frameTimer = 0; 
            this.hasDealtDamage = false; 
        }
    }

    update(player) {
        if (this.hitFlash > 0) this.hitFlash--;
        if (!this.alive) { this.changeState('death'); this.updateAnimation(); return; }
        if (this.hitFlash > 0) { this.changeState('hurt'); this.updateAnimation(); return; }

        const currentTime = Date.now();
        if (this.isWaiting) {
            this.changeState('idle'); this.updateAnimation();
            if (currentTime >= this.waitUntil) { 
                this.isWaiting = false; 
                this.hasDealtDamage = false; 
            }
            return;
        }

        // Kiểm tra xem có đang ở bất kỳ state tấn công nào không
        if (this.state === 'attack1' || this.state === 'attack2') {
            this.updateAnimation();
            
            // Gây sát thương ở Frame số 2 (Bạn có thể điều chỉnh tùy animation)
            if (this.frameX === 2 && !this.hasDealtDamage) {
                const attackBox = { x: this.dir > 0 ? this.x + (this.w / 2) : this.x - this.attackRange, y: this.y, w: (this.w / 2) + this.attackRange, h: this.h };
                if (rectsOverlap(player, attackBox) && player.hp > 0) {
                    player.hp -= 20; 
                    player.invuln = 45;
                    player.vx = (player.x < this.x ? -1 : 1) * 5; 
                    player.vy = -4;
                    this.hasDealtDamage = true; 
                }
            }

            if (this.frameX >= 5) { 
                this.isWaiting = true; 
                this.waitUntil = currentTime + this.attackInterval; 
            }
            return;
        }

        // Logic chọn đòn đánh luân phiên
        const attackBox = { x: this.dir > 0 ? this.x + (this.w / 2) : this.x - this.attackRange, y: this.y, w: (this.w / 2) + this.attackRange, h: this.h };
        if (rectsOverlap(player, attackBox) && player.hp > 0) {
            // Đổi đòn đánh: Nếu đang là 1 thì chuyển 2, ngược lại
            this.lastAttack = (this.lastAttack === 1) ? 2 : 1;
            this.changeState('attack' + this.lastAttack);
        } else {
            this.changeState('run');
            this.dir = (player.x + player.w / 2 < this.x + this.w / 2) ? -1 : 1;
            this.x += this.speed * this.dir;
            this.x = Math.max(this.minX, Math.min(this.x, this.maxX - this.w));
            this.updateAnimation();
        }
    }

    updateAnimation() {
        // Cấu hình số frame cho từng loại (điều chỉnh nếu Attack2 có số frame khác Attack1)
        const stateFrames = { idle: 4, hurt: 2, death: 6, run: 6, attack1: 6, attack2: 6 };
        const maxFrames = stateFrames[this.state] || 6;
        
        this.frameTimer++;
        if (this.frameTimer >= this.frameSpeed) {
            this.frameTimer = 0;
            if (this.state === 'death' || this.state === 'attack1' || this.state === 'attack2') { 
                if (this.frameX < maxFrames - 1) this.frameX++; 
            }
            else { this.frameX = (this.frameX + 1) % maxFrames; }
        }
    }

    draw(ctx) {
        ctx.save(); ctx.imageSmoothingEnabled = false;
        
        const imgs = { 
            idle: bossIdle, 
            run: bossRun, 
            attack1: bossAttack1, 
            attack2: bossAttack2, 
            hurt: bossHurt, 
            death: bossDeath 
        };
        
        // Lấy ảnh dựa theo state hiện tại
        const currentImg = imgs[this.state] || bossRun;
        
        if (this.dir === 1) {
            ctx.translate(this.x + this.w, this.y); 
            ctx.scale(-1, 1);
            ctx.drawImage(currentImg, this.frameX * this.frameW, 0, this.frameW, this.frameH, 0, 0, this.w, this.h);
        } else {
            ctx.drawImage(currentImg, this.frameX * this.frameW, 0, this.frameW, this.frameH, this.x, this.y, this.w, this.h);
        }
        ctx.restore();

        // Vẽ máu
        if (this.hp > 0 && this.hp < this.maxHp) {
            const barW = this.w * 0.5;
            const barH = 6;
            const barX = this.x + (this.w - barW) / 2;
            const barY = this.y - 15;
            ctx.fillStyle = 'rgba(0,0,0,0.7)'; ctx.fillRect(barX, barY, barW, barH);
            ctx.fillStyle = '#ff4d4d';
            ctx.fillRect(barX, barY, barW * Math.max(0, this.hp / this.maxHp), barH);
        }
    }
}