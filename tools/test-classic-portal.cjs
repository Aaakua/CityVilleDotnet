const { chromium } = require(process.env.CV_PLAYWRIGHT_MODULE);
const assert = require('node:assert/strict');
const fs = require('node:fs/promises');
const path = require('node:path');
const crypto = require('node:crypto');

(async () => {
    const base = 'http://127.0.0.1:5221';
    const output = process.env.CV_BROWSER_REPORT;
    await fs.mkdir(output, {recursive:true});
    const browser = await chromium.launch({channel:'chrome',headless:true});
    try {
        for (const viewport of [{width:1440,height:900},{width:390,height:844}]) {
            const context = await browser.newContext({viewport});
            const page = await context.newPage();
            const response = await page.goto(base+'/Account/Login', {waitUntil:'domcontentloaded'});
            assert(response.ok());
            await page.locator('.cv-auth .card').waitFor({state:'visible'});
            await page.locator('#login-submit').waitFor({state:'visible'});
            assert(await page.evaluate(()=>getComputedStyle(document.querySelector('.cv-auth')).backgroundImage.includes('gradient')));
            assert(await page.evaluate(()=>document.documentElement.scrollWidth <= innerWidth+1),'Horizontal overflow in login');
            await page.screenshot({path:path.join(output,'login-'+viewport.width+'.png')});
            await page.goto(base+'/Account/Register',{waitUntil:'domcontentloaded'});
            await page.locator('#registerForm').waitFor({state:'visible'});
            assert(await page.evaluate(()=>document.documentElement.scrollWidth <= innerWidth+1),'Horizontal overflow in registration');
            await page.screenshot({path:path.join(output,'register-'+viewport.width+'.png')});
            if (viewport.width===1440) {
                const username='Browser'+crypto.randomBytes(4).toString('hex');
                const password='Browser!'+crypto.randomBytes(12).toString('hex');
                await page.locator('#floatingUsername').fill(username);
                await page.locator('#floatingPassword').fill(password);
                await page.locator('#floatingConfirmPassword').fill(password);
                await Promise.all([
                    page.waitForURL('**/Game**',{waitUntil:'domcontentloaded',timeout:60000}),
                    page.locator('#registerSubmit').click()
                ]);
                await page.locator('.cv-navbar').waitFor({state:'visible'});
                assert(await page.locator('body.cv-portal').count()===1);
                assert(await page.locator('#flashapp').count()===1 || await page.locator('#cvGame').count()===1);
                await page.screenshot({path:path.join(output,'game-shell.png'),timeout:30000});
            }
            await context.close();
        }
        console.log('Browser verified desktop/mobile account forms, CSS, no horizontal overflow and authenticated game shell; Flash gameplay not certified.');
    } finally {
        await browser.close();
    }
})().catch(error=>{console.error(error);process.exitCode=1;});
