class Player {
    constructor() {
        // Tọa độ mặc định khi hồi sinh hoặc khởi tạo
        this.startX = 60;
        this.startY = 350;
        
        this.reset();

        // ---------- TẢI ẢNH CHO PLAYER ----------
        this.imgIdle = new Image(); this.imgIdle.src = 'player/assets/_idle.png';
        this.imgRun = new Image(); this.imgRun.src = 'player/assets/_run.png';
        this.imgAttack = new Image(); this.imgAttack.src = 'player/assets/_attack.png';
        this.imgJump = new Image(); this.imgJump.src = 'player/assets/_Jump.png';
        this.imgFall = new Image(); this.imgFall.src = 'player/assets/_JumpFallInbetween.png';

        this.SPRITE_W = 120;
        this.SPRITE_H = 80;

        // Đăng ký sự kiện tải ảnh với trình quản lý asset toàn cục
        if (typeof assetLoaded === 'function') {
            this.imgIdle.onload = assetLoaded;
            this.imgRun.onload = assetLoaded;
            this.imgAttack.onload = assetLoaded;
            this.imgJump.onload = assetLoaded;
            this.imgFall.onload = assetLoaded;
        }
    }

    // Hàm reset trạng thái (dùng khi hồi sinh hoặc chuyển đổi map)
    reset() {
        this.x = this.startX;
        this.y = this.startY;
        this.w = 24;
        this.h = 36;
        this.vx = 0;
        this.vy = 0;
        this.speed = 3.2;
        this.onGround = false;
        this.jumps = 0;
        this.maxJumps = 2;
        this.facing = 1;
        this.hp = 100;
        this.maxHp = 100;
        this.attackCooldown = 0;
        this.attackTimer = 0;
        this.invuln = 0;
        this.state = 'IDLE';
        this.animFrame = 0;
        this.animTimer = 0;
        this.animSpeed = 6;
        this.jumpPressed = false;
    }

    attack() {
        if (this.attackCooldown <= 0 && this.hp > 0) {
            this.attackTimer = 24;
            this.attackCooldown = 32;
            this.state = 'ATTACK';
            this.animFrame = 0;
            this.animTimer = 0;
        }
    }

    update(keys, platforms, W, H, GRAVITY, GROUND_FRICTION) {
        const previousState = this.state;

        if (this.attackTimer > 0) {
            this.state = 'ATTACK';
        } else if (!this.onGround) {
            this.state = this.vy < 0 ? 'JUMP' : 'FALL';
        } else if (Math.abs(this.vx) > 0.5) {
            this.state = 'RUN';
        } else {
            this.state = 'IDLE';
        }

        if (this.state !== previousState) {
            this.animFrame = 0;
            this.animTimer = 0;
        }

        this.animTimer++;
        let maxFrames = 10;                             
        if (this.state === 'RUN') maxFrames = 10;     
        if (this.state === 'ATTACK') maxFrames = 4;   
        if (this.state === 'JUMP') maxFrames = 3;     
        if (this.state === 'FALL') maxFrames = 2;     

        if (this.animTimer >= this.animSpeed) {
            this.animFrame = (this.animFrame + 1) % maxFrames;
            this.animTimer = 0;
        }

        if (this.hp > 0) {
            if (this.attackTimer <= 0) {
                if (keys['ArrowLeft']) { this.vx = -this.speed; this.facing = -1; }
                else if (keys['ArrowRight']) { this.vx = this.speed; this.facing = 1; }
                else { this.vx *= GROUND_FRICTION; if (Math.abs(this.vx) < 0.05) this.vx = 0; }
            } else {
                this.vx *= 0.75;
            }

            if ((keys['Space'] || keys['KeyW']) && !this.jumpPressed && this.attackTimer <= 0) {
                if (this.jumps < this.maxJumps) {
                    this.vy = -9.5;
                    this.jumps++;
                }
                this.jumpPressed = true;
            }
        } else {
            this.vx *= GROUND_FRICTION;
            if (Math.abs(this.vx) < 0.05) this.vx = 0;
        }
        
        if (!keys['Space'] && !keys['KeyW']) this.jumpPressed = false;

        this.vy += GRAVITY;
        if (this.vy > 14) this.vy = 14;

        this.x += this.vx;
        this.y += this.vy;
        this.x = Math.max(0, Math.min(W - this.w, this.x));

        this.onGround = false;
        for (const p of platforms) {
            const feet = { x: this.x, y: this.y + this.h - 4, w: this.w, h: 8 };
            // Gọi hàm rectsOverlap toàn cục từ index.html
            if (rectsOverlap(feet, p) && this.vy >= 0 && this.y + this.h - this.vy <= p.y + 2) {
                this.y = p.y - this.h;
                this.vy = 0;
                this.onGround = true;
                this.jumps = 0;
            }
        }
        if (this.y > H) {
            this.x = this.startX; this.y = this.startY; this.vy = 0;
            this.hp -= 15;
        }

        if (this.attackCooldown > 0) this.attackCooldown--;
        if (this.attackTimer > 0) this.attackTimer--;
        if (this.invuln > 0) this.invuln--;
    }

    draw(ctx, loadedAssets, totalAssets) {
        ctx.save();
        if (this.invuln > 0 && Math.floor(this.invuln / 4) % 2 === 0) ctx.globalAlpha = 0.4;

        if (loadedAssets >= totalAssets) {
            ctx.translate(this.x + this.w / 2, this.y + this.h);
            ctx.scale(this.facing, 1);

            let currentImg = this.imgIdle;
            if (this.state === 'RUN') currentImg = this.imgRun;
            if (this.state === 'ATTACK') currentImg = this.imgAttack;
            if (this.state === 'JUMP') currentImg = this.imgJump;
            if (this.state === 'FALL') currentImg = this.imgFall;

            ctx.drawImage(
                currentImg,
                this.animFrame * this.SPRITE_W, 0, this.SPRITE_W, this.SPRITE_H,
                -this.SPRITE_W / 2, -this.SPRITE_H,
                this.SPRITE_W, this.SPRITE_H
            );
        } else {
            ctx.fillStyle = '#cfe8ff'; ctx.fillRect(this.x, this.y, this.w, this.h);
        }
        ctx.restore();
    }
}